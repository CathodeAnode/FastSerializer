using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class UnmanagedFormatterTests
    {
        [Test]
        public void RoundTripsUnmanagedTypes()
        {
            TestHelper.ConvertEqual<UnmanagedFormatter<byte>, byte>(0x5A);
            TestHelper.ConvertEqual<UnmanagedFormatter<int>, int>(int.MinValue);
            TestHelper.ConvertEqual<UnmanagedFormatter<double>, double>(5432.23452345);
            TestHelper.ConvertEqual<UnmanagedFormatter<TestPoint>, TestPoint>(new TestPoint { X = -7, Y = 42 });
        }
    }
}
