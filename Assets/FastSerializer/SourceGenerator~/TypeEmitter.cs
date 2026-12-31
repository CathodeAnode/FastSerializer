using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CathodeAnode.FastSerializer.Generator
{
    internal static class TypeEmitter
    {
        private const string Runtime = "global::CathodeAnode.FastSerializer";

        public static string? Emit(INamedTypeSymbol type, SourceProductionContext context, TypeClassifier classifier)
        {
            List<MemberEntry> entries = new();
            bool hasErrors = false;
            bool hasCustomFormatter = false;
            ISymbol?[] excludedProperties = type.GetMembers().OfType<IFieldSymbol>()
                .Where(field => field.AssociatedSymbol is IPropertySymbol && IsExcluded(field))
                .Select(field => field.AssociatedSymbol)
                .ToArray();

            foreach (ISymbol member in type.GetMembers())
            {
                ITypeSymbol? memberType = GetMemberType(member);
                if (memberType is null || excludedProperties.Contains(member, SymbolEqualityComparer.Default))
                {
                    continue;
                }

                if (member is IPropertySymbol { SetMethod.IsInitOnly: true })
                {
                    context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnsupportedMemberType,
                        member.Locations[0], type.Name, member.Name, memberType.ToDisplayString()));
                    hasErrors = true;
                    continue;
                }

                string? receiver;
                int knownByteSize;
                if (classifier.TryGetCustomFormatter(member, memberType, out string? customReceiver, out string? invalidFormatter))
                {
                    if (invalidFormatter is not null)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidCustomFormatter,
                            member.Locations[0], type.Name, member.Name, invalidFormatter, memberType.ToDisplayString()));
                        hasErrors = true;
                        continue;
                    }

                    receiver = customReceiver!;
                    knownByteSize = 0;
                    hasCustomFormatter = true;
                }
                else
                {
                    receiver = classifier.GetReceiver(memberType);
                    if (receiver is null)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnsupportedMemberType,
                            member.Locations[0], type.Name, member.Name, memberType.ToDisplayString()));
                        hasErrors = true;
                        continue;
                    }

                    knownByteSize = GetKnownByteSize(memberType);
                }

                entries.Add(new MemberEntry(member, memberType, receiver, knownByteSize));
            }

            if (hasErrors)
            {
                return null;
            }

            StringBuilder write = new();
            StringBuilder read = new();
            int batchIndex = 0;

            if (type.IsReferenceType)
            {
                EmitClassWrite(TypeClassifier.FullName(type), entries, write, read, ref batchIndex);
            }
            else if (!hasCustomFormatter && classifier.CanBlitStruct(type))
            {
                string fullName = TypeClassifier.FullName(type);
                write.AppendLine("writer.WriteUnmanaged(in value);");
                read.AppendLine($"value = reader.ReadUnmanaged<{fullName}>();");
            }
            else
            {
                EmitMembers(entries, 0, write, read, ref batchIndex);
            }

            return RenderType(type, write.ToString(), read.ToString());
        }

        private static void EmitClassWrite(
            string name,
            List<MemberEntry> entries,
            StringBuilder write,
            StringBuilder read,
            ref int batchIndex)
        {
            int leadingPrimitives = 0;
            int leadingBytes = 1;
            while (leadingPrimitives < entries.Count && entries[leadingPrimitives].KnownByteSize > 0)
            {
                leadingBytes += entries[leadingPrimitives].KnownByteSize;
                leadingPrimitives++;
            }

            // Write: fold the non-null flag together with any immediately following primitive members.
            write.AppendLine("""
                if (value is null)
                {
                    writer.WriteUnmanaged(false);
                    return;
                }
                """);

            if (leadingPrimitives > 0)
            {
                string buf = $"__buf{batchIndex++}";
                write.AppendLine($"global::System.Span<byte> {buf} = writer.ReserveBytes({leadingBytes});");
                write.AppendLine($"{Runtime}.FastSerializerWriter.WriteAt({buf}, 0, true);");
                int offset = 1;
                for (int i = 0; i < leadingPrimitives; i++)
                {
                    EmitBatchedWrite(entries[i], buf, offset, write);
                    offset += entries[i].KnownByteSize;
                }
            }
            else
            {
                write.AppendLine("writer.WriteUnmanaged(true);");
            }

            // Read: must check the non-null flag before reading member bytes.
            read.AppendLine($$"""
                if (!reader.ReadUnmanaged<bool>())
                {
                    value = null;
                    return;
                }
                value ??= new {{name}}();
                """);

            if (leadingPrimitives > 0)
            {
                string buf = $"__buf{batchIndex++}";
                int payloadBytes = leadingBytes - 1;
                read.AppendLine($"global::System.ReadOnlySpan<byte> {buf} = reader.ReadBytes({payloadBytes});");
                int offset = 0;
                for (int i = 0; i < leadingPrimitives; i++)
                {
                    EmitBatchedRead(entries[i], buf, offset, read);
                    offset += entries[i].KnownByteSize;
                }
            }

            EmitMembers(entries, leadingPrimitives, write, read, ref batchIndex);
        }

        private static void EmitMembers(
            List<MemberEntry> entries,
            int startIndex,
            StringBuilder write,
            StringBuilder read,
            ref int batchIndex)
        {
            int i = startIndex;
            while (i < entries.Count)
            {
                if (entries[i].KnownByteSize > 0)
                {
                    int end = i;
                    int totalBytes = 0;
                    while (end < entries.Count && entries[end].KnownByteSize > 0)
                    {
                        totalBytes += entries[end].KnownByteSize;
                        end++;
                    }

                    if (end - i > 1)
                    {
                        string buf = $"__buf{batchIndex++}";
                        write.AppendLine($"global::System.Span<byte> {buf} = writer.ReserveBytes({totalBytes});");
                        read.AppendLine($"global::System.ReadOnlySpan<byte> {buf} = reader.ReadBytes({totalBytes});");
                        int offset = 0;
                        for (int j = i; j < end; j++)
                        {
                            EmitBatchedWrite(entries[j], buf, offset, write);
                            EmitBatchedRead(entries[j], buf, offset, read);
                            offset += entries[j].KnownByteSize;
                        }

                        i = end;
                        continue;
                    }
                }

                EmitMember(entries[i].Member, entries[i].Receiver, write, read);
                i++;
            }
        }

        private static void EmitBatchedWrite(MemberEntry entry, string buf, int offset, StringBuilder write)
        {
            string access = $"value.{Identifier(entry.Member.Name)}";
            if (entry.Member is IFieldSymbol)
            {
                write.AppendLine($"{Runtime}.FastSerializerWriter.WriteAt({buf}, {offset}, in {access});");
            }
            else
            {
                string local = $"__{entry.Member.Name}";
                write.AppendLine($"var {local} = {access};");
                write.AppendLine($"{Runtime}.FastSerializerWriter.WriteAt({buf}, {offset}, in {local});");
            }
        }

        private static void EmitBatchedRead(MemberEntry entry, string buf, int offset, StringBuilder read)
        {
            string access = $"value.{Identifier(entry.Member.Name)}";
            string typeName = TypeClassifier.FullName(entry.Type);
            read.AppendLine($"{access} = {Runtime}.FastSerializerReader.ReadAt<{typeName}>({buf}, {offset});");
        }

        private static int GetKnownByteSize(ITypeSymbol type)
        {
            if (type.TypeKind == TypeKind.Enum && type is INamedTypeSymbol named && named.EnumUnderlyingType is not null)
            {
                type = named.EnumUnderlyingType;
            }

            return type.SpecialType switch
            {
                SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte => 1,
                SpecialType.System_Char or SpecialType.System_Int16 or SpecialType.System_UInt16 => 2,
                SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 4,
                SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double => 8,
                SpecialType.System_Decimal => 16,
                _ => 0
            };
        }

        private static string RenderType(INamedTypeSymbol type, string write, string read)
        {
            string name = TypeClassifier.FullName(type);
            string valueType = type.IsReferenceType ? name + "?" : name;
            string kind = type.IsValueType ? "struct" : "class";
            string source = $$"""
                partial {{kind}} {{Identifier(type.Name)}}
                {
                    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                    public static void Serialize(ref {{Runtime}}.FastSerializerWriter writer, in {{valueType}} value)
                    {
                {{Indent(write, 8)}}
                    }

                    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                    public static void Deserialize(ref {{Runtime}}.FastSerializerReader reader, ref {{valueType}} value)
                    {
                {{Indent(read, 8)}}
                    }

                    [global::UnityEngine.Scripting.Preserve]
                    public readonly struct Formatter : {{Runtime}}.IFormatter<{{valueType}}>
                    {
                        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                        public void Serialize(ref {{Runtime}}.FastSerializerWriter writer, in {{valueType}} value)
                        {
                            {{name}}.Serialize(ref writer, in value);
                        }

                        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
                        public void Deserialize(ref {{Runtime}}.FastSerializerReader reader, ref {{valueType}} value)
                        {
                            {{name}}.Deserialize(ref reader, ref value);
                        }
                    }
                }
                """;

            if (!type.ContainingNamespace.IsGlobalNamespace)
            {
                source = $"namespace {type.ContainingNamespace}\n{{\n{Indent(source, 4)}\n}}";
            }

            return $"// <auto-generated/>\n#nullable enable annotations\n{source}\n";
        }

        private static bool IsExcluded(ISymbol member)
        {
            return TypeClassifier.HasAttribute(member, "System.NonSerializedAttribute");
        }

        private static ITypeSymbol? GetMemberType(ISymbol member)
        {
            if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public || IsExcluded(member))
            {
                return null;
            }

            return member switch
            {
                IFieldSymbol { IsReadOnly: false, IsImplicitlyDeclared: false } field => field.Type,
                IPropertySymbol
                {
                    IsIndexer: false,
                    GetMethod.DeclaredAccessibility: Accessibility.Public,
                    SetMethod.DeclaredAccessibility: Accessibility.Public
                } property => property.Type,
                _ => null
            };
        }

        private static void EmitMember(ISymbol member, string receiver, StringBuilder write, StringBuilder read)
        {
            string access = $"value.{Identifier(member.Name)}";
            if (member is IFieldSymbol)
            {
                write.AppendLine($"{receiver}.Serialize(ref writer, in {access});");
                read.AppendLine($"{receiver}.Deserialize(ref reader, ref {access});");
                return;
            }

            // A property cannot be passed by reference. Start with its current value
            // so a formatter can reuse existing storage, then call the setter once.
            write.AppendLine($"{receiver}.Serialize(ref writer, {access});");
            string local = $"__{member.Name}";
            read.AppendLine($"var {local} = {access};");
            read.AppendLine($"{receiver}.Deserialize(ref reader, ref {local});");
            read.AppendLine($"{access} = {local};");
        }

        private static string Identifier(string name)
        {
            return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
        }

        private static string Indent(string source, int spaces)
        {
            string prefix = new(' ', spaces);
            return string.Join("\n", source.TrimEnd().Split('\n').Select(line => line.Length == 0 ? "" : prefix + line));
        }

        private readonly struct MemberEntry
        {
            public readonly ISymbol Member;
            public readonly ITypeSymbol Type;
            public readonly string Receiver;
            public readonly int KnownByteSize;

            public MemberEntry(ISymbol member, ITypeSymbol type, string receiver, int knownByteSize)
            {
                Member = member;
                Type = type;
                Receiver = receiver;
                KnownByteSize = knownByteSize;
            }
        }
    }
}
