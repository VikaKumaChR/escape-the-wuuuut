using System.IO;
using System.Text;
using DepthLab.Absurd;
using DistortedSpace.Localization;
using NUnit.Framework;
using UnityEngine;

namespace DepthLab.Tests
{
    public class AbsurdAnnexTests
    {
        [Test]
        public void LaunchElevation_PicksTheLowArcAndRejectsTargetsOutOfReach()
        {
            float elevation = ForcedPerspectiveMath.LaunchElevation(10f, 0f, 10f, 9.81f);
            Assert.That(elevation * Mathf.Rad2Deg, Is.EqualTo(39.41f).Within(.05f));
            Assert.That(float.IsNaN(ForcedPerspectiveMath.LaunchElevation(100f, 0f, 10f, 9.81f)), Is.True);
        }

        [Test]
        public void PlacementDistance_PutsTheFarFaceOnTheSurfaceAndNearLimitKeepsClearance()
        {
            float distance = ForcedPerspectiveMath.PlacementDistance(10f, 2f, .5f);
            Assert.That(distance + .5f * distance / 2f, Is.EqualTo(10f).Within(1e-4f));
            float near = ForcedPerspectiveMath.NearLimit(.3f, 2f, .5f);
            Assert.That(near - .5f * near / 2f, Is.EqualTo(.3f).Within(1e-4f));
        }

        [Test]
        public void ScaleForDistance_KeepsTheVisualAngleConstant()
        {
            float before = ForcedPerspectiveMath.VisualAngleDeg(.5f, 2f);
            float scaled = ForcedPerspectiveMath.ScaleForDistance(.5f, 2f, 7f);
            Assert.That(ForcedPerspectiveMath.VisualAngleDeg(scaled, 7f), Is.EqualTo(before).Within(1e-3f));
        }

        [TestCase(2f, 80f)]
        [TestCase(100f, ForcedPerspectiveMath.MaxMass)]
        [TestCase(.01f, ForcedPerspectiveMath.MinMass)]
        public void MassForScale_FollowsVolumeWithinPhysicsLimits(float ratio, float expected)
        {
            Assert.That(ForcedPerspectiveMath.MassForScale(10f, ratio), Is.EqualTo(expected).Within(1e-3f));
        }

        [Test]
        public void TwistAboutForward_MeasuresWristRollButNotPointing()
        {
            Quaternion start = Quaternion.Euler(10f, 20f, 0f);
            Assert.That(ForcedPerspectiveMath.TwistAboutForward(start, start * Quaternion.AngleAxis(30f, Vector3.forward)),
                Is.EqualTo(30f).Within(.01f));
            Assert.That(ForcedPerspectiveMath.TwistAboutForward(start, start * Quaternion.AngleAxis(40f, Vector3.up)),
                Is.EqualTo(0f).Within(.01f));
        }

        [Test]
        public void CanSwap_RequiresZoneHiddenDoorsLookingAwayAndCooldown()
        {
            Assert.That(ForcedPerspectiveMath.CanSwap(true, 0f, false, 5f), Is.True);
            Assert.That(ForcedPerspectiveMath.CanSwap(false, 0f, false, 5f), Is.False);
            Assert.That(ForcedPerspectiveMath.CanSwap(true, .8f, false, 5f), Is.False);
            Assert.That(ForcedPerspectiveMath.CanSwap(true, 0f, true, 5f), Is.False);
            Assert.That(ForcedPerspectiveMath.CanSwap(true, 0f, false, .5f), Is.False);
        }

        [Test]
        public void SignedAzimuthError_IsPositiveWhenPointingRightOfTheTarget()
        {
            Vector3 target = new Vector3(0f, 0f, 10f);
            Assert.That(ForcedPerspectiveMath.SignedAzimuthError(Vector3.zero, new Vector3(1f, .3f, 1f), target),
                Is.EqualTo(45f).Within(.01f));
            Assert.That(ForcedPerspectiveMath.SignedAzimuthError(Vector3.zero, new Vector3(-1f, 0f, 1f), target),
                Is.EqualTo(-45f).Within(.01f));
        }

        [TestCase(0f, 0f, AbsurdZone.Lobby)]
        [TestCase(0f, 20f, AbsurdZone.Hall)]
        [TestCase(-12f, 16.7f, AbsurdZone.P1)]
        [TestCase(-17f, 22f, AbsurdZone.P2)]
        [TestCase(-13f, 27f, AbsurdZone.P3)]
        [TestCase(-11f, 18f, AbsurdZone.Room)]
        [TestCase(30f, 0f, AbsurdZone.Outside)]
        public void ZoneAt_MatchesTheFloorPlan(float x, float z, AbsurdZone expected)
        {
            Assert.That(AbsurdLayout.ZoneAt(new Vector3(x, 1.6f, z)), Is.EqualTo(expected));
        }

        [Test]
        public void Csv_FormatsInvariantFixedPointAndLeavesNaNEmpty()
        {
            var builder = new StringBuilder();
            AbsurdCsv.AppendFixed3(builder, -1.2345f);
            builder.Append('|');
            AbsurdCsv.AppendFixed3(builder, float.NaN);
            builder.Append('|');
            AbsurdCsv.AppendFixed3(builder, -.0001f);
            Assert.That(builder.ToString(), Is.EqualTo("-1.235||0.000"));
        }

        [Test]
        public void Telemetry_WritesTheHeaderAndEventRowsWithEveryColumn()
        {
            var telemetry = new AbsurdTelemetry();
            Assert.That(telemetry.Begin("UnitTest"), Is.True);
            string path = telemetry.FilePath;
            try
            {
                telemetry.Log(new AbsurdEvent("grab", "crate, \"big\"")
                {
                    distance = 1.5f, scaleRatio = 2f, inputMode = "mouse", inView = 0
                });
                telemetry.End();
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                Assert.That(AbsurdTelemetry.Columns.Length, Is.EqualTo(30));
                Assert.That(lines.Length, Is.EqualTo(2));
                Assert.That(lines[0], Is.EqualTo(string.Join(",", AbsurdTelemetry.Columns)));
                Assert.That(CountCells(lines[1]), Is.EqualTo(30));
                StringAssert.Contains("\"crate, \"\"big\"\"\"", lines[1]);
            }
            finally
            {
                telemetry.End();
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void Lines_CoverEveryCueInBothTonesAndEveryKeyIsLocalized()
        {
            int cues = System.Enum.GetValues(typeof(AbsurdCue)).Length;
            Assert.That(AbsurdLines.Count, Is.EqualTo(cues));
            Assert.That(AbsurdLines.NeutralCount, Is.EqualTo(cues));
            Assert.That(AbsurdLines.EmotionCount, Is.EqualTo(cues));
            Assert.That(AbsurdLines.IdCount, Is.EqualTo(cues));
            foreach (string key in AbsurdLines.AllKeys())
                Assert.That(Loc.Has(key), Is.True, "Missing strings.csv row: " + key);
            string[] interfaceKeys =
            {
                PressurePlate.ReadoutKey, PressurePlate.LatchedKey, ProbeQuestion.QuestionKey, ProbeQuestion.YesKey,
                ProbeQuestion.NoKey, AbsurdPortal.TitleKey, AbsurdPortal.LockedKey, AbsurdPortal.OpenKey,
                AbsurdPortal.EnterKey, AbsurdPortal.ParticipantKey, AbsurdPortal.TextureOnKey, AbsurdPortal.TextureOffKey,
                AbsurdPortal.ToneAbsurdKey, AbsurdPortal.ToneNeutralKey, AbsurdPortal.UnlockOnKey, AbsurdPortal.UnlockOffKey
            };
            foreach (string key in interfaceKeys)
                Assert.That(Loc.Has(key), Is.True, "Missing strings.csv row: " + key);
        }

        [TestCase("key", .6f, SocketResult.Ok)]
        [TestCase("key", .47f, SocketResult.TooSmall)]
        [TestCase("key", .73f, SocketResult.TooBig)]
        [TestCase("boot", .6f, SocketResult.WrongObject)]
        public void Socket_AcceptsOnlyTheKeyAtSixtyCentimetresPlusMinusTwentyPercent(string id, float size,
            SocketResult expected)
        {
            Assert.That(SizeSocket.Judge(id, AbsurdAnnex.KeyId, size, .6f, .2f), Is.EqualTo(expected));
        }

        private static int CountCells(string line)
        {
            int cells = 1;
            bool quoted = false;
            foreach (char c in line)
            {
                if (c == '"') quoted = !quoted;
                else if (c == ',' && !quoted) cells++;
            }
            return cells;
        }
    }
}
