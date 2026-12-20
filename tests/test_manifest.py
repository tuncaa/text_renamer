import os
import tempfile
import unittest

from text_renamer import read_manifest_targets


class ReadManifestTargetsTests(unittest.TestCase):
    def test_reads_unicode_paths_from_nul_delimited_manifest(self):
        targets = ["C:\\files\\絵文字🎵.txt", "D:\\folder with spaces\\𡈽.txt"]
        with tempfile.NamedTemporaryFile(delete=False) as manifest:
            manifest.write("\0".join(targets).encode("utf-8") + b"\0")
            manifest_path = manifest.name

        try:
            self.assertEqual(read_manifest_targets(manifest_path), targets)
        finally:
            os.remove(manifest_path)

    def test_ignores_empty_entries(self):
        with tempfile.NamedTemporaryFile(delete=False) as manifest:
            manifest.write(b"\0C:\\files\\one.txt\0\0")
            manifest_path = manifest.name

        try:
            self.assertEqual(
                read_manifest_targets(manifest_path),
                ["C:\\files\\one.txt"],
            )
        finally:
            os.remove(manifest_path)


if __name__ == "__main__":
    unittest.main()
