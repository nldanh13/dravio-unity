import contextlib
import io
import subprocess
import tempfile
import unittest
from pathlib import Path
from dravio_workspace_guard import classify, parse_status, sync_main, ref, status


class WorkspaceGuardTests(unittest.TestCase):
    def test_status_and_rename(self):
        items = parse_status(b" M Assets/Foo.fbx.meta\0?? Assets/Some Art.jpg\0R  new.cs\0old.cs\0")
        self.assertEqual(len(items), 3)
        self.assertEqual(items[2]["previous_path"], "old.cs")
        self.assertEqual(classify(items[0]["path"]), "unity_guid_and_import_settings_review")
        self.assertEqual(classify("Assets/Dravio/Art/TerrainBeautyPass/rock.obj"),
                         "terrain_inputs_and_generated_assets_review")

    def test_safe_sync_keeps_local_files_and_old_stash(self):
        with tempfile.TemporaryDirectory() as td:
            base = Path(td)
            repo = base / "work"
            remote = base / "remote.git"
            subprocess.run(["git", "init", "--bare", str(remote)], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(repo)], check=True, capture_output=True)
            def g(*a):
                return subprocess.run(["git", "-C", str(repo), *a], check=True,
                                      capture_output=True).stdout.decode().strip()
            g("config", "user.name", "Test")
            g("config", "user.email", "test@example.invalid")
            (repo / ".gitignore").write_text("/.dravio-local/\n")
            (repo / "asset.meta").write_text("guid: original\n")
            g("add", ".")
            g("commit", "-m", "base")
            g("remote", "add", "origin", str(remote))
            g("push", "-u", "origin", "main")
            g("switch", "-c", "art")
            (repo / "asset.meta").write_text("old stash\n")
            g("stash", "push", "-m", "old")
            old = ref(repo, "refs/stash")
            (repo / "asset.meta").write_text("guid: original\nmeshCompression: 2\n")
            (repo / "new asset.jpg").write_bytes(b"local-art")
            with contextlib.redirect_stdout(io.StringIO()):
                sync_main(repo)
            self.assertEqual(g("branch", "--show-current"), "main")
            self.assertEqual((repo / "new asset.jpg").read_bytes(), b"local-art")
            self.assertIn("meshCompression: 2", (repo / "asset.meta").read_text())
            self.assertEqual(ref(repo, "stash@{1}"), old)
            self.assertTrue(g("for-each-ref", "refs/dravio/workspace-backups"))
            self.assertEqual(len(status(repo)), 2)

    def test_diverged_head_stops_without_stashing(self):
        with tempfile.TemporaryDirectory() as td:
            base = Path(td)
            repo = base / "work"
            remote = base / "remote.git"
            subprocess.run(["git", "init", "--bare", str(remote)], check=True, capture_output=True)
            subprocess.run(["git", "init", "-b", "main", str(repo)], check=True, capture_output=True)
            def g(*a):
                return subprocess.run(["git", "-C", str(repo), *a], check=True,
                                      capture_output=True).stdout.decode().strip()
            g("config", "user.name", "Test")
            g("config", "user.email", "test@example.invalid")
            (repo / "asset").write_text("base")
            g("add", ".")
            g("commit", "-m", "base")
            g("remote", "add", "origin", str(remote))
            g("push", "-u", "origin", "main")
            g("switch", "-c", "unmerged-art")
            (repo / "asset").write_text("not merged")
            g("commit", "-am", "local")
            (repo / "extra").write_text("keep")
            with self.assertRaisesRegex(RuntimeError, "not included"):
                sync_main(repo)
            self.assertEqual(g("branch", "--show-current"), "unmerged-art")
            self.assertIsNone(ref(repo, "refs/stash"))
            self.assertEqual((repo / "extra").read_text(), "keep")


if __name__ == "__main__":
    unittest.main()
