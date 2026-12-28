using System;
using System.IO;
using System.Collections.Generic;
using LocalServer;
using NUnit.Framework;

namespace WordOnline.Tests
{
    public class LocalServerBundleTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "Rust server 한글 " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, true);

        [Test]
        public void WindowsArmUsesX64OnlyWhenNoNativeUrlIsAvailable()
        {
            var release = new LocalServerRelease { version = "2.0.0", assets = new Dictionary<string, string>() };
            Assert.That(release.SelectPlatform("windows-arm64"), Is.Null);
            release.assets["windows-x64"] = "x64.zip";
            Assert.That(release.SelectPlatform("windows-arm64"), Is.EqualTo("windows-x64"));
            release.assets["windows-arm64"] = "arm64.zip";
            Assert.That(release.SelectPlatform("windows-arm64"), Is.EqualTo("windows-arm64"));
            Assert.That(release.SelectPlatform("windows-x64"), Is.EqualTo("windows-x64"));
            Assert.That(release.SelectPlatform("macos-arm64"), Is.Null);
            Assert.That(release.SelectPlatform(null), Is.Null);
            release.assets["windows-arm64"] = " ";
            Assert.That(release.SelectPlatform("windows-arm64"), Is.EqualTo("windows-x64"));
        }

        [Test]
        public void SameVersionCanUpgradeFromLegacyX64ToArmWithoutOverwritingX64()
        {
            const string arm = "windows-arm64";
            const string x64 = "windows-x64";
            var release = new LocalServerRelease
            {
                version = "2.0.0",
                assets = new Dictionary<string, string> { [x64] = "x64.zip" }
            };
            void Install(string cache, string version)
            {
                string path = Path.Combine(cache, version);
                Directory.CreateDirectory(path);
                File.WriteAllText(Path.Combine(path, "ac-game.exe"), "fixture");
            }

            string legacy = Path.Combine(directory, "bundles-rust");
            string native = LocalServerBundle.CacheDirectory(directory, arm);
            Install(legacy, release.version);
            Install(native, ".3.0.0-staging");
            InstalledBundle old = LocalServerBundle.FindInstalled(directory, arm);
            Assert.That(old.Platform, Is.EqualTo(x64));
            Assert.That(release.OffersUpdate(arm, old), Is.False);
            release.assets[arm] = "arm64.zip";
            Assert.That(release.OffersUpdate(arm, old), Is.True);
            Install(native, release.version);
            InstalledBundle current = LocalServerBundle.FindInstalled(directory, arm);
            Assert.That(current.Platform, Is.EqualTo(arm));
            Assert.That(release.OffersUpdate(arm, current), Is.False);
            Assert.That(LocalServerBundle.FindInstalled(directory, x64).Root, Is.EqualTo(old.Root));
            release.assets.Remove(arm);
            Assert.That(release.OffersUpdate(arm, current), Is.False);
            release.version = "2.1.0";
            Assert.That(release.OffersUpdate(arm, current), Is.True);
            Install(legacy, release.version);
            Assert.That(LocalServerBundle.FindInstalled(directory, arm).Platform, Is.EqualTo(x64));
        }

        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        [TestCase(false, true)]
        public void FindsNativeBundleWithOrWithoutArchiveFolder(bool windows, bool nested)
        {
            string root = nested ? Path.Combine(directory, "local-server") : directory;
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, windows ? "ac-game.exe" : "ac-game"), "fixture");
            Assert.That(LocalServerBundle.ResolveRoot(directory, windows), Is.EqualTo(root));
            Assert.That(LocalServerBundle.ResolveRoot(directory, !windows), Is.Null);
        }

        [Test]
        public void LegacyJavaBundleIsNotAnInstalledRustServer()
        {
            string root = Path.Combine(directory, "local-server");
            string javaBin = Path.Combine(root, "jre", "bin");
            Directory.CreateDirectory(javaBin);
            File.WriteAllText(Path.Combine(root, "local-server.jar"), "fixture");
            File.WriteAllText(Path.Combine(javaBin, "java.exe"), "fixture");
            File.WriteAllText(Path.Combine(javaBin, "java"), "fixture");
            Assert.That(LocalServerBundle.ResolveRoot(directory, true), Is.Null);
            Assert.That(LocalServerBundle.ResolveRoot(directory, false), Is.Null);
        }

        [Test]
        public void IncompleteBundleIsNotSelected()
        {
            File.WriteAllText(Path.Combine(directory, "VERSION"), "0.1.0");
            Directory.CreateDirectory(Path.Combine(directory, "ac-game.exe"));
            Assert.That(LocalServerBundle.ResolveRoot(directory, true), Is.Null);
            Assert.That(LocalServerBundle.ResolveRoot(directory, false), Is.Null);
        }
    }
}
