using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using CathodeAnode.FastSerializer.Formatters;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Managed formatter lookup. Generated serializers and Burst jobs call concrete formatters directly.</summary>
    public static class FormatterProvider
    {
        private static readonly Dictionary<Type, BuiltInFormatterAttribute> s_builtIns =
            typeof(FormatterProvider).Assembly.GetCustomAttributes<BuiltInFormatterAttribute>().ToDictionary(entry => entry.Target);

        private static readonly Dictionary<Type, Type> s_custom = new();

        // Registering an element also invalidates cached collections of that element.
        private static volatile int s_version;

        private static class Cache<T>
        {
            public static IFormatter<T>? Value;
            public static volatile int Version = -1;
        }

        /// <summary>An explicit registration takes priority over generated and generic formatters.</summary>
        public static void Register<T>(IFormatter<T> formatter)
        {
            if (formatter is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(formatter));
            }

            lock (s_custom)
            {
                // Collections need a struct formatter that calls this exact instance.
                s_custom[typeof(T)] = typeof(RegisteredFormatter<T>);
                Cache<T>.Value = formatter;
                s_version++;
                Cache<T>.Version = s_version;
            }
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

            lock (s_custom)
            {
                s_custom[genericTypeDefinition] = formatterTypeDefinition;
                s_version++;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IFormatter<T> Get<T>()
        {
            IFormatter<T>? result = Cache<T>.Value;
            if (result is not null && Cache<T>.Version == s_version)
            {
                return result;
            }

            return GetSlow<T>();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static IFormatter<T> GetSlow<T>()
        {
            if (Cache<T>.Version != s_version)
            {
                Resolve<T>();
            }

            IFormatter<T>? result = Cache<T>.Value;
            if (result is null)
            {
                ThrowHelper.ThrowFormatterNotRegistered(typeof(T));
            }

            return result;
        }

        private static void Resolve<T>()
        {
            lock (s_custom)
            {
                // Exact registrations already hold the caller's instance in Cache<T>.
                if (Cache<T>.Version != s_version && !s_custom.ContainsKey(typeof(T)))
                {
                    Type? formatter = FindFormatter(typeof(T));
                    Cache<T>.Value = formatter is null ? null : (IFormatter<T>?)Activator.CreateInstance(formatter);
                }

                Cache<T>.Version = s_version;
            }
        }

        private static Type? FindFormatter(Type type)
        {
            if (type.IsDefined(typeof(FastSerializableAttribute), false))
            {
                return type.GetNestedType("Formatter");
            }

            if (type.IsSZArray)
            {
                return Bind(s_builtIns[typeof(Array)], new[] { type.GetElementType()! });
            }

            Type definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            if (type.IsGenericType && s_custom.TryGetValue(definition, out Type custom))
            {
                return CloseCustom(custom, type.GenericTypeArguments);
            }

            if (!type.IsAbstract && s_builtIns.TryGetValue(definition, out BuiltInFormatterAttribute entry))
            {
                return type.IsGenericType
                    ? Bind(entry, type.GenericTypeArguments)
                    : entry.Formatter;
            }

            if (!type.IsValueType || !UnsafeUtility.IsUnmanaged(type) || ContainsNativeStorage(type))
            {
                return null;
            }

            Type? element = FixedElement(type);
            return element is null
                ? typeof(UnmanagedFormatter<>).MakeGenericType(type)
                : Bind(s_builtIns[typeof(INativeList<>)], new[] { element }, type);
        }

        private static Type? Bind(BuiltInFormatterAttribute entry, Type[] elements, Type? container = null)
        {
            Type[] children = new Type[elements.Length];
            for (int i = 0; i < elements.Length; i++)
            {
                Type element = elements[i];

                if (s_custom.TryGetValue(element, out Type registered))
                {
                    children[i] = registered;
                    continue;
                }

                // A newly deserialized element has no native allocation to fill.
                Type? child = element.IsDefined(typeof(NativeContainerAttribute), false) ? null : FindFormatter(element);
                if (child is null)
                {
                    return null;
                }

                children[i] = child.IsValueType ? child : typeof(RegisteredFormatter<>).MakeGenericType(element);
            }

            Type[] arguments = container is null ? elements : new[] { container }.Concat(elements).ToArray();
            return entry.BulkFormatter is not null && children.All(IsRaw)
                ? entry.BulkFormatter.MakeGenericType(arguments)
                : entry.Formatter.MakeGenericType(arguments.Concat(children).ToArray());
        }

        private static bool IsRaw(Type formatter) =>
            formatter.IsGenericType && formatter.GetGenericTypeDefinition() == typeof(UnmanagedFormatter<>);

        private static Type? CloseCustom(Type formatter, Type[] arguments)
        {
            // MakeGenericType enforces struct but not the full unmanaged constraint.
            Type[] parameters = formatter.GetGenericArguments();
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].CustomAttributes.Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsUnmanagedAttribute")
                    && (!UnsafeUtility.IsUnmanaged(arguments[i]) || ContainsNativeStorage(arguments[i])))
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
                return null;
            }
        }

        private static Type? FixedElement(Type type)
        {
            // Unity's inline lists and strings expose their element through INativeList<T>.
            if (type.Assembly != typeof(INativeList<>).Assembly)
            {
                return null;
            }

            return type.GetInterfaces().FirstOrDefault(i =>
                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(INativeList<>))?.GenericTypeArguments[0];
        }

        private static bool ContainsNativeStorage(Type type)
        {
            if (type.IsPointer || type == typeof(IntPtr) || type == typeof(UIntPtr)
                || type.IsDefined(typeof(NativeContainerAttribute), false)
                || typeof(INativeDisposable).IsAssignableFrom(type))
            {
                return true;
            }

            if (type.IsPrimitive || type.IsEnum)
            {
                return false;
            }

            Type? element = FixedElement(type);
            return element is not null
                ? ContainsNativeStorage(element)
                : type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Any(field => ContainsNativeStorage(field.FieldType));
        }
    }
}
