#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

usage() {
  echo "Uso: $0 [pasta-mods] | $0 --install-only pasta-mods" >&2
  echo "Opcional: ONI_MANAGED=/caminho/OxygenNotIncluded_Data/Managed" >&2
}
install_only=false
mods_dir=""
if [[ ${1:-} == --install-only ]]; then
  [[ $# -eq 2 && -n "$2" ]] || { usage; exit 1; }
  install_only=true
  mods_dir="$2"
elif [[ $# -gt 1 || ${1:-} == --* ]]; then
  usage; exit 1
elif [[ $# -eq 1 ]]; then
  [[ -n "$1" ]] || { usage; exit 1; }
  mods_dir="$1"
fi
if [[ -n "$mods_dir" && ! -d "$mods_dir" ]]; then
  echo 'Informe uma pasta mods existente.' >&2; exit 1
fi

payload="$PWD/dist/RobotDockingStation"
manifest="$PWD/dist/RDS_DIST_SHA256.txt"
verify_payload() {
  [[ -f "$manifest" && -s "$payload/RobotDockingStation.dll" ]] &&
    cmp -s mod_info.yaml "$payload/mod_info.yaml" &&
    cmp -s mod.yaml "$payload/mod.yaml" &&
    cmp -s THIRD_PARTY_NOTICES.txt "$payload/THIRD_PARTY_NOTICES.txt" &&
    cmp -s LICENSE.txt "$payload/LICENSE.txt" &&
    cmp -s TRANSLATION_LICENSE.txt "$payload/TRANSLATION_LICENSE.txt" &&
    cmp -s TRANSLATION_LICENSE.txt "$payload/translation_templates/TRANSLATION_LICENSE.txt" &&
    # Compare the complete current inventory, not just entries named by the
    # stored manifest. Reject links and special files instead of following them.
    (cd "$payload" &&
      [[ -z "$(find . ! -type d ! -type f -print -quit)" ]] &&
      find . -type f -print0 | sort -z | xargs -0 sha256sum | cmp -s -- "$manifest" -)
}

if [[ "$install_only" == false ]]; then
  # Explicit override wins, including an invalid override (fail rather than
  # silently compiling against another game installation).
  if [[ -z ${ONI_MANAGED:-} ]]; then
    suffix=steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed
    candidates=(
      "$HOME/.local/share/Steam/$suffix"
      "$HOME/.steam/steam/$suffix"
      "$HOME/.steam/debian-installation/$suffix"
      "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam/$suffix"
      "/media/douglas/707bedd2-196b-41e3-ba48-f1db89451502/SteamLibrary/$suffix"
    )
    for candidate in "${candidates[@]}"; do
      if [[ -f "$candidate/Assembly-CSharp.dll" ]]; then
        ONI_MANAGED="$candidate"
        break
      fi
    done
  fi
  [[ -n ${ONI_MANAGED:-} ]] || { echo 'Bibliotecas ONI não encontradas. Defina ONI_MANAGED (veja o README).' >&2; exit 1; }
  ONI_MANAGED="$(realpath -- "$ONI_MANAGED")"
  export ONI_MANAGED
  for lib in Assembly-CSharp Assembly-CSharp-firstpass FMODUnity 0Harmony UnityEngine UnityEngine.CoreModule UnityEngine.UIModule UnityEngine.TextRenderingModule Newtonsoft.Json UnityEngine.UI Unity.TextMeshPro; do
    [[ -f "$ONI_MANAGED/$lib.dll" ]] || { echo "Biblioteca ausente: $ONI_MANAGED/$lib.dll" >&2; exit 1; }
  done
  command -v dotnet >/dev/null || { echo 'SDK dotnet não encontrado.' >&2; exit 1; }
  echo "Bibliotecas ONI: $ONI_MANAGED"

  # Fresh staging: no previous binaries or animations in the new distribution.
  stage="$(mktemp -d "$PWD/.rds-stage.XXXXXX")"
  trap 'rm -rf -- "$stage"' EXIT
  dotnet build --no-incremental src/RobotDockingStation.csproj -c Release -o "$stage/build"
  [[ -s "$stage/build/RobotDockingStation.dll" ]] || { echo 'Build não gerou RobotDockingStation.dll.' >&2; exit 1; }
  staged="$stage/RobotDockingStation"
  mkdir -p "$staged/translation_templates"
  cp "$stage/build/RobotDockingStation.dll" mod.yaml mod_info.yaml parking_capacity.txt THIRD_PARTY_NOTICES.txt LICENSE.txt TRANSLATION_LICENSE.txt "$staged/"
  cp -a anim "$staged/"
  cp src/Translations/*.json TRANSLATING.md TRANSLATION_LICENSE.txt tools/validate_translation.py "$staged/translation_templates/"
  (cd "$staged" && find . -type f -print0 | sort -z | xargs -0 sha256sum > "$stage/RDS_DIST_SHA256.txt")
  (cd "$staged" && sha256sum -c --quiet "$stage/RDS_DIST_SHA256.txt")

  # Keep the historical build output for local debugging; distribution is
  # generated independently. Replace only the generated project dist payload.
  mkdir -p build dist
  cp -a "$stage/build/." build/
  if [[ -e "$payload" || -L "$payload" ]]; then
    mv -- "$payload" "$stage/previous-dist"
  fi
  if ! mv -- "$staged" "$payload"; then
    if [[ -e "$stage/previous-dist" || -L "$stage/previous-dist" ]]; then mv -- "$stage/previous-dist" "$payload"; fi
    exit 1
  fi
  mv -- "$stage/RDS_DIST_SHA256.txt" "$manifest"
fi

verify_payload || { echo 'Distribuição ausente, versão diferente ou integridade inválida. Compile novamente antes de instalar.' >&2; exit 1; }

if [[ -n "$mods_dir" ]]; then
  target="$mods_dir/Local/RobotDockingStation"
  mkdir -p "$target"
  cp "$payload"/{RobotDockingStation.dll,mod.yaml,mod_info.yaml,THIRD_PARTY_NOTICES.txt,LICENSE.txt,TRANSLATION_LICENSE.txt} "$target/"
  [[ -f "$target/parking_capacity.txt" ]] || cp "$payload/parking_capacity.txt" "$target/"
  cp -a "$payload/anim" "$target/"
  mkdir -p "$target/translation_templates"
  cp -a "$payload/translation_templates/." "$target/translation_templates/"
  echo "Instalado em $target"
else
  echo "Mod preparado em $payload"
  echo 'Para instalar sem recompilar, feche o jogo e use: ./build.sh --install-only "pasta-mods"'
fi
