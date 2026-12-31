"""Prepare the isolated Unity project for the two-passenger Relay build."""
from pathlib import Path
from shutil import copy2, copytree

root = Path(__file__).resolve().parents[1]
project = root / "Builds" / "TrainOnline"
network = project / "Assets" / "TrainNetwork"
network.mkdir(parents=True, exist_ok=True)

for folder in ("ProjectSettings", "Packages"):
    copytree(root / folder, project / folder, dirs_exist_ok=True)

source = root / "Assets" / "TrainNetwork"
for name in ("TrainRoom.cs", "TrainRoom.cs.meta", "TrainPlayer.cs.meta",
             "TrainPlayer.prefab", "TrainPlayer.prefab.meta", "Train.unity", "Train.unity.meta"):
    copy2(source / name, network)
copytree(source / "Editor", network / "Editor", dirs_exist_ok=True)

scene_guid = next(line.split()[1] for line in (network / "Train.unity.meta").read_text().splitlines()
                  if line.startswith("guid:"))
(project / "ProjectSettings" / "EditorBuildSettings.asset").write_text(
    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1045 &1\nEditorBuildSettings:\n"
    "  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Scenes:\n  - enabled: 1\n"
    f"    path: Assets/TrainNetwork/Train.unity\n    guid: {scene_guid}\n  m_configObjects: {{}}\n"
)

game = root / "TrainLocal" / "Assets" / "Train"
for name in ("Round.cs", "Round.cs.meta", "Editor/RoundChecks.cs", "Editor/RoundChecks.cs.meta"):
    copy2(game / name, network / name)
for script in Path(__file__).parent.rglob("*.cs"):
    copy2(script, network / script.relative_to(Path(__file__).parent))

print(project)
