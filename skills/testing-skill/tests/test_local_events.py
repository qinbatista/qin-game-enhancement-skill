import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "scripts"))
import optional_profile as fx


class LocalEvents(unittest.TestCase):
    def test_split_by_use_without_losing_gameplay_data(self):
        for web in (False, True):
            with self.subTest(web=web), tempfile.TemporaryDirectory() as directory:
                root = Path(directory)
                path = root / "Assets/Resources/Plan.json"
                path.parent.mkdir(parents=True)
                idle, event = dict(cue="Idle", count=4), dict(cue="Prize", count=7)
                plan = dict(sourceSha="fixture", direction=dict(strokes=[idle, event]))
                path.write_text(json.dumps(plan))
                result = {}
                fx.publish(path, root, result, bank=True)
                self.assertEqual(json.loads(fx.checked(root, result).read_text())["strokes"], [idle])
                fx.separate(path, bank=True, web=web)
                self.assertEqual(json.loads((root/"qin-cue-source.json").read_text()), plan)
                self.assertEqual(json.loads(path.read_text())["direction"]["strokes"], [] if web else [idle])
                with self.assertRaises(FileExistsError):
                    fx.separate(path, bank=True, web=web)

    def test_budget_applies_before_separation(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            path = root/"motion.json"
            path.write_text(json.dumps(dict(direction=dict(strokes=[dict(cue="Prize", count=161)]))))
            with self.assertRaises(ValueError):
                fx.publish(path, root, {}, bank=True)

    def test_target_source_and_every_curve_must_match(self):
        event = dict(cue="Pay", shape="pulse", color="FAA123", count=4, x=0, y=0, dx=2,
                     dy=4, spread=3, bend=4, size=20, seconds=.72)
        motion = dict(sourceSha="fixture", direction=dict(strokes=[dict(cue="Idle"), event]))
        bank = dict(schema=1, source="fixture", key="qin.fx.web", strokes=[dict(event, seconds=.72000002861)])
        self.assertEqual(fx.verify_bank(motion, bank, "qin.fx.web")["tracks"], ["Pay"])
        for change in (dict(source="other"), dict(key="qin.fx.native"), dict(strokes=[]),
                       dict(strokes=[dict(event, size=0)]), dict(strokes=[dict(event, cue="Idle")])):
            with self.assertRaises(ValueError):
                fx.verify_bank(motion, dict(bank, **change), "qin.fx.web")

    def test_disconnected_browser_defers_the_first_request(self):
        import subprocess
        plugin = Path(__file__).resolve().parents[3]/"assets/canvas/Plugins/WebGL/QinStageFx.jslib"
        subprocess.run(["node", "-e", """
const vm = require('node:vm'), assert = require('node:assert/strict')
const library = {}, browser = {}
vm.runInNewContext(require('node:fs').readFileSync(process.argv[1],'utf8'),
  { LibraryManager: {library}, mergeInto: Object.assign, navigator: browser })
for(const [state, answer] of [[undefined,1],[true,1],[false,0],[true,1]]) {
  browser.onLine = state
  assert.equal(library.QinStageFxOnline(), answer)
}
""", str(plugin)], check=True)
