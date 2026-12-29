using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests
{
    public class FormatterProviderTests
    {
        private struct ManagedElement
        {
            public string Text;
        }

        private sealed class Box<T> { }

        private readonly struct BoxFormatter<T> : IFormatter<Box<T>> where T : unmanaged
        {
            public void Serialize(ref Writer writer, in Box<T> value) { }
            public void Deserialize(ref Reader reader, ref Box<T> value) { }
        }

        private readonly struct CustomFormatter : IFormatter<List<ManagedElement>>
        {
            public void Serialize(ref Writer writer, in List<ManagedElement> value) { }
            public void Deserialize(ref Reader reader, ref List<ManagedElement> value) { }
        }

        [Test]
        public void ResolvesAndCachesBuiltInFormatters()
        {
            Assert.IsInstanceOf<UnmanagedFormatter<int>>(FormatterProvider.Get<int>());
            Assert.IsInstanceOf<StringFormatter>(FormatterProvider.Get<string>());
            Assert.IsInstanceOf<FixedStringFormatter<FixedString32Bytes>>(FormatterProvider.Get<FixedString32Bytes>());
            Assert.IsInstanceOf<NativeListFormatter<int>>(FormatterProvider.Get<NativeList<int>>());
            Assert.IsInstanceOf<ListFormatter<int>>(FormatterProvider.Get<List<int>>());
            Assert.IsInstanceOf<ArrayFormatter<int>>(FormatterProvider.Get<int[]>());
            Assert.IsInstanceOf<NullableFormatter<int>>(FormatterProvider.Get<int?>());
            Assert.IsInstanceOf<DictionaryFormatter<int, byte>>(FormatterProvider.Get<Dictionary<int, byte>>());
            Assert.AreSame(FormatterProvider.Get<int>(), FormatterProvider.Get<int>());
        }

        [Test]
        public void RejectsUnsupportedBulkCopies()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<List<string>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<ManagedElement[]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<ManagedElement?>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Dictionary<int, ManagedElement>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<GeneratedPoint[]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<int[,]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<int?[]>());
        }

        [Test]
        public void CanRegisterAfterFailedLookup()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<List<ManagedElement>>());
            FormatterProvider.Register(new CustomFormatter());
            Assert.IsInstanceOf<CustomFormatter>(FormatterProvider.Get<List<ManagedElement>>());
        }

        [Test]
        public void GenericRegistrationInvalidatesEarlierMiss()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<int>>());
            FormatterProvider.RegisterGeneric(typeof(Box<>), typeof(BoxFormatter<>));
            Assert.IsInstanceOf<BoxFormatter<int>>(FormatterProvider.Get<Box<int>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<ManagedElement>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<string>>());
        }
    }
}
