using FluentAssertions;
using Moq;
using NINA.Astrometry;
using NINA.Core.Model;
using NINA.Joko.Plugin.Orbitals.Calculations;
using NINA.Profile.Interfaces;
using NUnit.Framework;
using SGPdotNET.CoordinateSystem;
using SGPdotNET.Observation;
using SGPdotNET.TLE;
using System;
using SgpAngle = SGPdotNET.Util.Angle;

namespace NINA.Joko.Plugin.Orbitals.Tests.Calculations {

    [TestFixture]
    public class TLEObjectTests {
        private const double Latitude = 47.0;
        private const double Longitude = 11.0;

        /// <summary>
        /// NINA stores the observer's elevation in meters but SGP.NET takes kilometers.
        /// Passing it through unconverted puts a 2,000 m site 2,000 km up, above the ISS.
        /// </summary>
        [Test]
        public void PositionAt_ElevatedSite_ConvertsElevationToKilometers() {
            var tle = new Tle(
                "ISS (ZARYA)",
                "1 25544U 98067A   21001.00000000  .00002182  00000-0  42955-4 0  9996",
                "2 25544  51.6422  76.5699 0003071 168.4765 191.6487 15.48932609313526");
            var at = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var site = new GeodeticCoordinate(SgpAngle.FromDegrees(Latitude), SgpAngle.FromDegrees(Longitude), 2.0);
            var expected = site.Observe(new Satellite(tle).Predict(at), at);

            var target = new TLEObject(tle, null, ProfileAtElevation(2000.0), Epoch.J2000, TimeSpan.FromSeconds(5));
            var actual = target.PositionAt(at).TopoCoordinates;

            actual.Altitude.Degree.Should().BeApproximately(expected.Elevation.Degrees, 1e-6);
            actual.Azimuth.Degree.Should().BeApproximately(expected.Azimuth.Degrees, 1e-6);
        }

        private static IProfileService ProfileAtElevation(double meters) {
            var astrometry = new Mock<IAstrometrySettings>();
            astrometry.SetupGet(a => a.Latitude).Returns(Latitude);
            astrometry.SetupGet(a => a.Longitude).Returns(Longitude);
            astrometry.SetupGet(a => a.Elevation).Returns(meters);
            astrometry.SetupGet(a => a.Horizon).Returns((CustomHorizon)null);
            var profile = new Mock<IProfile>();
            profile.SetupGet(p => p.AstrometrySettings).Returns(astrometry.Object);
            var service = new Mock<IProfileService>();
            service.SetupGet(s => s.ActiveProfile).Returns(profile.Object);
            return service.Object;
        }
    }
}
