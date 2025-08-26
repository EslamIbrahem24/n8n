# Eslam Idea VR Training Simulation - Setup Guide

## Prerequisites

### Required Software
- **Unity 2022.3 LTS** or later
- **Meta XR SDK** (Oculus Integration)
- **Android Build Support** (for APK generation)
- **Git** (for version control)

### Hardware Requirements
- **Development Machine**: Windows 10/11 or macOS
- **VR Device**: Meta Quest 3 (for testing)
- **USB-C Cable**: For device connection and debugging

## Installation Steps

### 1. Unity Project Setup

1. **Download Unity Hub** from [unity.com](https://unity.com/download)
2. **Install Unity 2022.3 LTS** through Unity Hub
3. **Create New Project**:
   - Template: 3D (URP)
   - Project Name: EslamIdeaVR
   - Location: Choose your workspace directory

### 2. Import Project Files

1. **Copy Assets Folder**: Replace the default Assets folder with the project Assets folder
2. **Import Packages**: The project will automatically import required packages
3. **Resolve Dependencies**: Unity will resolve package dependencies

### 3. Meta XR SDK Installation

1. **Open Package Manager**: Window > Package Manager
2. **Add Package from Git URL**:
   ```
   https://github.com/oculus-samples/Unity-XR-Interaction-Toolkit.git
   ```
3. **Install Oculus XR Plugin**:
   - Search for "Oculus XR Plugin"
   - Install version 3.1.0 or later

### 4. Project Configuration

#### XR Plugin Management
1. **Enable XR**: Edit > Project Settings > XR Plug-in Management
2. **Check Oculus**: Ensure Oculus is checked for Android platform
3. **Configure Oculus Settings**:
   - Target Device: Quest 3
   - Display Mode: Single Pass Instanced
   - Low Overhead Mode: Enabled

#### Player Settings
1. **Switch Platform**: File > Build Settings > Android
2. **Player Settings**:
   - Company Name: Your Organization
   - Product Name: Eslam Idea VR Training
   - Target Architectures: ARM64
   - Scripting Backend: IL2CPP
   - Target API Level: Android 13.0

#### Graphics Settings
1. **Render Pipeline**: Ensure URP is active
2. **Quality Settings**: Set to Medium for Quest 3 optimization
3. **Color Space**: Linear (recommended for URP)

### 5. Scene Setup

#### Create Main Scene
1. **Create New Scene**: File > New Scene
2. **Add XR Origin**: GameObject > XR > XR Origin (VR)
3. **Add XR Interaction Manager**: GameObject > XR > XR Interaction Manager
4. **Add Game Manager**: Create empty GameObject and add GameManager script

#### Setup Module Scenes
1. **Create Module Scenes**: File > New Scene (create 3 scenes)
2. **Name Scenes**: PreProcedure, IVInsertion, PostProcedure
3. **Add to Build Settings**: File > Build Settings > Add Open Scenes

### 6. AI Integration Setup

#### OpenAI Configuration
1. **Get API Key**: Sign up at [openai.com](https://openai.com)
2. **Set API Key**: In AIConversationManager script, set openAIKey
3. **Test Connection**: Run scene to verify AI integration

#### Fallback Mode
- If no API key is provided, the system will use simulated responses
- This allows for testing without external dependencies

### 7. Asset Integration

#### 3D Models
1. **Import Models**: Place 3D models in Assets/Models folder
2. **Setup Materials**: Apply URP materials to models
3. **Configure Colliders**: Add appropriate colliders for interaction

#### Audio Assets
1. **Import Audio**: Place audio files in Assets/Audio folder
2. **Configure Audio Sources**: Set up audio sources in scenes
3. **Test Audio**: Verify audio playback in VR

### 8. Testing and Validation

#### Editor Testing
1. **Play Mode**: Test basic functionality in Unity Editor
2. **XR Simulation**: Use XR Simulation for basic VR testing
3. **Performance**: Monitor frame rate and memory usage

#### Device Testing
1. **Connect Quest 3**: Via USB-C cable
2. **Enable Developer Mode**: In Oculus app settings
3. **Build and Deploy**: Build APK and install on device
4. **Runtime Testing**: Test all modules on actual hardware

## Common Issues and Solutions

### Build Errors
- **Missing Dependencies**: Ensure all packages are properly installed
- **Platform Issues**: Verify Android platform is selected
- **Scripting Errors**: Check for compilation errors in Console

### Performance Issues
- **Frame Rate Drops**: Reduce quality settings or optimize models
- **Memory Issues**: Check texture sizes and model complexity
- **Loading Delays**: Optimize asset loading and scene transitions

### XR Issues
- **Hand Tracking**: Verify Oculus XR Plugin is properly configured
- **Passthrough**: Ensure Quest 3 passthrough is enabled
- **Haptics**: Test haptic feedback on actual device

## Optimization Checklist

### Performance
- [ ] Use URP mobile shaders
- [ ] Optimize 3D models (LOD, texture compression)
- [ ] Enable occlusion culling
- [ ] Minimize draw calls
- [ ] Test on Quest 3 device

### Quality
- [ ] Verify 90 FPS performance
- [ ] Check visual quality on device
- [ ] Test all interaction modes
- [ ] Validate audio quality

### Functionality
- [ ] Test all training modules
- [ ] Verify AI conversation system
- [ ] Check performance tracking
- [ ] Validate haptic feedback

## Deployment

### APK Generation
1. **Build Settings**: Configure for release build
2. **Build APK**: File > Build Settings > Build
3. **Sign APK**: Use appropriate keystore for distribution
4. **Test APK**: Install and test on Quest 3

### Distribution
1. **Sideloading**: Install directly on Quest 3
2. **Enterprise**: Use Meta Quest for Business
3. **App Lab**: Submit to Meta App Lab for public distribution

## Support and Resources

### Documentation
- **Unity Manual**: [docs.unity3d.com](https://docs.unity3d.com)
- **Meta Developer Hub**: [developer.oculus.com](https://developer.oculus.com)
- **XR Interaction Toolkit**: [docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit)

### Community
- **Unity Forums**: [forum.unity.com](https://forum.unity.com)
- **Meta Developer Forums**: [forums.oculus.com](https://forums.oculus.com)
- **GitHub Issues**: Report bugs and request features

## Next Steps

1. **Complete Setup**: Follow all installation steps
2. **Test Functionality**: Verify all features work correctly
3. **Customize Content**: Adapt for your specific training needs
4. **Deploy**: Build and distribute to your users
5. **Iterate**: Gather feedback and improve the system

This setup guide provides everything needed to get the Eslam Idea VR training simulation running. The system is designed to be production-ready and can be customized for specific institutional needs.