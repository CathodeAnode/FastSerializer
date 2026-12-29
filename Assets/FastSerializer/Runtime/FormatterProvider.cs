using System;
using System.Collections.Generic;
using System.Linq;
using CathodeAnode.FastSerializer.Formatters;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Managed formatter lookup. Generated serializers and Burst jobs call concrete formatters directly.</summary>
    public static class FormatterProvider
    {
        private static readonly Dictionary<Type, Type> s_bulkFormatters = new()
        {
            [typeof(Nullable<>)] = typeof(NullableFormatter<>),
            [typeof(List<>)] = typeof(ListFormatter<>),
            [typeof(NativeList<>)] = typeof(NativeListFormatter<>),
            [typeof(Dictionary<,>)] = typeof(DictionaryFormatter<,>)
        };

        private static readonly Dictionary<Type, Type> s_genericFormatters = new();
        private static volatile int s_version;

        private static class Cache<T>
        {
            public static volatile IFormatter<T>? Registered;
            public static IFormatter<T>? Resolved;
            public static volatile int Version = -1;
        }

        /// <summary>An explicit registration takes priority over generated and generic formatters.</summary>
        public static void Register<T>(IFormatter<T> formatter)
        {
            if (formatter is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(formatter));
            }

            Cache<T>.Registered = formatter;
        }

        /// <summary>Maps an open generic type to a formatter with the same type arguments.</summary>
        public static void RegisterGeneric(Type genericTypeDefinition, Type formatterTypeDefinition)
        {
            if (genericTypeDefinition is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(genericTypeDefinition));
            }

            if (formatterTypeDefinition is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(formatterTypeDefinition));
            }

            if (!genericTypeDefinition.IsGenericTypeDefinition || !formatterTypeDefinition.IsGenericTypeDefinition ||
                genericTypeDefinition.GetGenericArguments().Length != formatterTypeDefinition.GetGenericArguments().Length)
            {
                ThrowHelper.ThrowArgument("Expected open generic types with matching arity.", nameof(formatterTypeDefinition));
            }

            Type target = genericTypeDefinition.MakeGenericType(formatterTypeDefinition.GetGenericArguments());
            if (formatterTypeDefinition.IsAbstract ||
                !formatterTypeDefinition.GetInterfaces().Contains(typeof(IFormatter<>).MakeGenericType(target)))
            {
                ThrowHelper.ThrowArgument("The formatter must implement IFormatter<T> for the registered type.", nameof(formatterTypeDefinition));
            }

            lock (s_genericFormatters)
            {
                s_genericFormatters[genericTypeDefinition] = formatterTypeDefinition;
                s_version++;
            }
        }

        public static IFormatter<T> Get<T>()
        {
            IFormatter<T>? formatter = Cache<T>.Registered;
            if (formatter is not null)
            {
                return formatter;
            }

            if (Cache<T>.Version != s_version)
            {
                Resolve<T>();
            }

            formatter = Cache<T>.Resolved;
            if (formatter is null)
            {
                ThrowHelper.ThrowFormatterNotRegistered(typeof(T));
            }

            return formatter;
        }

        private static void Resolve<T>()
        {
            // Keep reflection off the hot path and out of static constructors so a failed
            // lookup never prevents a later explicit registration.
            lock (s_genericFormatters)
            {
                if (Cache<T>.Version == s_version)
                {
                    return;
                }

                Type? formatterType = FindFormatter(typeof(T));
                Cache<T>.Resolved = formatterType is null ? null : (IFormatter<T>?)Activator.CreateInstance(formatterType);
                Cache<T>.Version = s_version;
            }
        }

        private static Type? FindFormatter(Type type)
        {
            if (type == typeof(string))
            {
                return typeof(StringFormatter);
            }

            if (type.IsDefined(typeof(FastSerializableAttribute), false))
            {
                return type.GetNestedType("Formatter");
            }

            if (type.IsArray)
            {
                Type element = type.GetElementType()!;
                return type == element.MakeArrayType() && CanCopyRaw(element)
                    ? typeof(ArrayFormatter<>).MakeGenericType(element)
                    : null;
            }

            if (type.IsGenericType)
            {
                Type definition = type.GetGenericTypeDefinition();
                Type[] arguments = type.GetGenericArguments();
                if (s_genericFormatters.TryGetValue(definition, out Type custom))
                {
                    return CloseFormatter(custom, arguments);
                }

                if (s_bulkFormatters.TryGetValue(definition, out Type formatter))
                {
                    return Array.TrueForAll(arguments, CanCopyRaw) ? formatter.MakeGenericType(arguments) : null;
                }
            }

            if (!CanCopyRaw(type))
            {
                return null;
            }

            if (typeof(INativeList<byte>).IsAssignableFrom(type) && typeof(IUTF8Bytes).IsAssignableFrom(type))
            {
                return typeof(FixedStringFormatter<>).MakeGenericType(type);
            }

            return typeof(UnmanagedFormatter<>).MakeGenericType(type);
        }

        private static Type? CloseFormatter(Type formatter, Type[] arguments)
        {
            // MakeGenericType enforces the struct constraint but accepts structs containing references.
            Type[] parameters = formatter.GetGenericArguments();
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].CustomAttributes.Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsUnmanagedAttribute")
                    && !CanCopyRaw(arguments[i]))
                {
                    return null;
                }
            }

            try
            {
                return formatter.MakeGenericType(arguments);
            }
            catch (ArgumentException)
            {
                // The requested arguments do not satisfy the formatter's generic constraints.
                return null;
            }
        }

        private static bool CanCopyRaw(Type type)
        {
            return type.IsValueType && UnsafeUtility.IsUnmanaged(type)
                && !type.IsDefined(typeof(FastSerializableAttribute), false)
                && !(type.IsGenericType && s_bulkFormatters.ContainsKey(type.GetGenericTypeDefinition()));
        }
    }
}
