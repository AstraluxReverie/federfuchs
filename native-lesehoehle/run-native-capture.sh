#!/usr/bin/env bash
set -euo pipefail
base="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if [[ $# != 1 || ! -x "$1" ]]; then
    echo 'Usage: run-native-capture.sh /absolute/path/to/activated/Unity' >&2
    exit 2
fi
project="$base/Unity"
mkdir -p "$base/proof"
python3 "$base/materialize_model.py" --current
out="$(mktemp -d "$base/proof/native-XXXXXXXX")"
export FEDERFUCHS_UNITY_PROOF="$out"
echo "Fresh Unity run: $out"
"$1" -batchmode -quit -projectPath "$project" \
    -executeMethod Federfuchs.Native.Editor.CaptureReferenceBuild.BuildAndCapture \
    -logFile "$out/editor.log"
grep -q 'FEDERFUCHS_UNITY_CAPTURE_OK' "$out/editor.log"
for image in Federfuchs-Unity-URP.png Federfuchs-Unity-Hochformat.png Federfuchs-Unity-Rueckblick.png; do
    test -s "$out/$image"
done
grep -q '^pipeline=UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset$' "$out/Unity-render.txt"
grep -Eq '^graphics=.+$' "$out/Unity-render.txt"
! grep -q '^graphics=Null$' "$out/Unity-render.txt"
cat "$out/Unity-render.txt"
