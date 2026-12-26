DEPLOY_DIR="/home/kurtis/.local/share/com.kesomannen.gale/peak/profiles/Dev/BepInEx/plugins/Campfire Campout"
CURRENT_DIR=$( cd -- "$( dirname -- "${BASH_SOURCE[0]}" )" &> /dev/null && pwd )
BUILD_DIR="$CURRENT_DIR/build"

DLL="$CURRENT_DIR/artifacts/bin/CampfireCampout/release/Diney.CampfireCampout.dll"
BUILD_NAME="Diney.CampfireCampout.zip"

dotnet build -c Release
cp "$DLL" "$BUILD_DIR"
cp "$CURRENT_DIR/resources"/* "$BUILD_DIR"

cd -- "$BUILD_DIR"
rm -- "$BUILD_NAME"

cp -- ./* "$DEPLOY_DIR"


zip "$BUILD_NAME" ./*
