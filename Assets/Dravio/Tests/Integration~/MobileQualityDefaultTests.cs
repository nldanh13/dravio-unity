using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class MobileQualityDefaultTests
    {
        [Test]
        public void Desktop_StartsOnMedium()
        {
            Assert.That(DravioQualityTiers.DefaultFor(false, 2048), Is.EqualTo(DravioQualityTier.Medium));
            Assert.That(DravioQualityTiers.DefaultFor(false, 32000), Is.EqualTo(DravioQualityTier.Medium));
        }

        [Test]
        public void Phone_StartsOnLow_UnderSixGigabytes()
        {
            Assert.That(DravioQualityTiers.DefaultFor(true, 3800), Is.EqualTo(DravioQualityTier.Low));
            Assert.That(DravioQualityTiers.DefaultFor(true, 5999), Is.EqualTo(DravioQualityTier.Low));
            Assert.That(DravioQualityTiers.DefaultFor(true, 0), Is.EqualTo(DravioQualityTier.Low));
            Assert.That(DravioQualityTiers.DefaultFor(true, 6000), Is.EqualTo(DravioQualityTier.Medium));
            Assert.That(DravioQualityTiers.DefaultFor(true, 12000), Is.EqualTo(DravioQualityTier.Medium));
        }
    }
}
