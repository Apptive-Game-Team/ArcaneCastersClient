import json
from pathlib import Path
import tempfile
import unittest
import zipfile

import legacy_transition as transition


class LegacyTransitionTests(unittest.TestCase):
    def test_first_complete_release_is_discoverable_by_old_clients(self):
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "notices"
            version = "1.11.0"
            transition.write_notices("v" + version, [], out)
            real = {name for rid in transition.SUPPORTED for name in transition.names(version, rid)}
            uploaded = real | {p.name for p in out.iterdir()}
            for rid in ("win-x64", "linux-x64", "osx-arm64", "osx-x64"):
                self.assertTrue(set(transition.names(version, rid)) <= uploaded)
            for path in out.glob("*.zip"):
                with zipfile.ZipFile(path) as archive:
                    self.assertEqual(archive.namelist(), ["INTEL-MAC-SUPPORT-ENDED.txt"])
            status = json.loads((out / "desktop-update-osx-x64.json").read_text(encoding="utf-8"))
            self.assertEqual(status["status"], "unsupported")
            self.assertNotIn("url", status)
            prior = dict(tag_name="v" + version, draft=False, prerelease=False,
                         assets=[dict(name=n, state="uploaded") for n in real])
            self.assertFalse(transition.needs_transition("v1.12.0", [prior]))
            self.assertTrue(transition.needs_transition("v1.12.0", [dict(prior, prerelease=True)]))
            prior["assets"][0]["state"] = "new"
            self.assertTrue(transition.needs_transition("v1.12.0", [prior]))

    def test_never_change_an_old_release(self):
        with self.assertRaises(ValueError):
            transition.needs_transition("v1.10.0", [])
