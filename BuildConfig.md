# Meta Quest 3 Build Configuration

## Unity Project Settings

### Player Settings
- **Platform**: Android
- **Target Architectures**: ARM64
- **Minimum API Level**: Android 10.0 (API level 29)
- **Target API Level**: Android 13.0 (API level 33)
- **Scripting Backend**: IL2CPP
- **Target Devices**: Quest 3

### XR Settings
- **XR Plug-in Management**: Enable Oculus
- **Oculus Settings**:
  - Target Device: Quest 3
  - Display Mode: Single Pass Instanced
  - Depth Submission Mode: 24-bit depth
  - Dash Support: Enabled
  - Low Overhead Mode: Enabled

### Graphics Settings
- **Render Pipeline**: Universal Render Pipeline (URP)
- **Color Space**: Linear
- **HDR**: Disabled (for mobile optimization)
- **Anti Aliasing**: FXAA
- **Quality Level**: Medium (optimized for Quest 3)

## Build Process

1. **Switch Platform to Android**
2. **Configure Player Settings** (see above)
3. **Build Settings**: Add all scenes
4. **Build APK** with development build option
5. **Sign APK** with debug or release keystore

## Performance Targets
- **Frame Rate**: 90 FPS stable
- **Resolution**: Quest 3 native (2064x2208 per eye)
- **Memory**: < 4GB total usage
- **Loading Time**: < 5 seconds per module

## Optimization Checklist
- [ ] Use URP mobile shaders
- [ ] Optimize 3D models (LOD, texture compression)
- [ ] Enable occlusion culling
- [ ] Use object pooling for frequently spawned objects
- [ ] Minimize draw calls
- [ ] Optimize audio (compression, streaming)
- [ ] Test on actual Quest 3 device