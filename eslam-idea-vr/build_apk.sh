#!/bin/bash

# Eslam Idea VR - APK Build Script for Meta Quest 3
# This script automates the Unity build process to generate a deployable APK

echo "=== Eslam Idea VR - APK Build Script ==="
echo "Target Platform: Meta Quest 3"
echo "Build Type: Release APK"
echo ""

# Check if Unity is installed
UNITY_PATH="/Applications/Unity/Hub/Editor/2022.3.20f1/Unity.app/Contents/MacOS/Unity"
if [ ! -f "$UNITY_PATH" ]; then
    UNITY_PATH="/c/Program Files/Unity/Hub/Editor/2022.3.20f1/Editor/Unity.exe"
fi

if [ ! -f "$UNITY_PATH" ]; then
    echo "ERROR: Unity not found. Please install Unity 2022.3.20f1 or update the path in this script."
    exit 1
fi

echo "Unity found at: $UNITY_PATH"
echo ""

# Build configuration
PROJECT_PATH="$(pwd)"
BUILD_PATH="$PROJECT_PATH/Builds/Android"
APK_NAME="EslamIdeaVR.apk"
BUILD_LOG="$PROJECT_PATH/build_log.txt"

echo "Project Path: $PROJECT_PATH"
echo "Build Path: $BUILD_PATH"
echo "APK Name: $APK_NAME"
echo ""

# Create build directory
mkdir -p "$BUILD_PATH"

echo "=== Starting Unity Build ==="
echo "This may take several minutes..."

# Execute Unity build command
"$UNITY_PATH" \
    -batchmode \
    -quit \
    -projectPath "$PROJECT_PATH" \
    -buildTarget Android \
    -executeMethod EslamIdea.Core.BuildScript.BuildAPK \
    -logFile "$BUILD_LOG" \
    -buildPath "$BUILD_PATH" \
    -apkName "$APK_NAME"

BUILD_EXIT_CODE=$?

echo ""
echo "=== Build Complete ==="

if [ $BUILD_EXIT_CODE -eq 0 ]; then
    echo "SUCCESS: APK built successfully!"
    echo "APK Location: $BUILD_PATH/$APK_NAME"
    echo ""
    echo "=== APK Details ==="
    ls -la "$BUILD_PATH/$APK_NAME"
    echo ""
    echo "=== Installation Instructions ==="
    echo "1. Enable Developer Mode on your Meta Quest 3"
    echo "2. Connect Quest 3 to computer via USB"
    echo "3. Run: adb install \"$BUILD_PATH/$APK_NAME\""
    echo "4. Or use SideQuest for easier installation"
else
    echo "ERROR: Build failed with exit code $BUILD_EXIT_CODE"
    echo "Check build log: $BUILD_LOG"
    exit $BUILD_EXIT_CODE
fi

echo ""
echo "=== Build Script Complete ==="