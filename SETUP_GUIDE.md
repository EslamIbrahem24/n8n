# Eslam Idea VR Project Setup Guide

## Prerequisites

### Required Software
- **Unity 2022.3 LTS** or later
- **Android Build Support** module for Unity
- **Android Studio** (for SDK tools)
- **Meta Quest 3** device
- **Meta Quest Developer Hub** (for device management)

### Required Unity Packages
- Universal Render Pipeline (URP)
- XR Interaction Toolkit
- XR Management
- Oculus XR Plugin
- TextMeshPro
- Input System

## Installation Steps

### 1. Unity Project Setup

1. **Create New Unity Project**
   - Open Unity Hub
   - Click "New Project"
   - Select "3D (URP)" template
   - Name: "Eslam Idea VR"
   - Location: Choose your workspace

2. **Install Required Packages**
   - Open Package Manager (Window > Package Manager)
   - Install the following packages:
     - Universal RP
     - XR Interaction Toolkit
     - XR Management
     - Oculus XR Plugin
     - TextMeshPro
     - Input System

3. **Configure Project Settings**
   - Open Project Settings (Edit > Project Settings)
   - Apply settings from `ProjectSettings.txt`
   - Switch to Android platform (File > Build Settings)

### 2. Meta Quest 3 Configuration

1. **Enable Developer Mode**
   - Install Meta Quest app on your phone
   - Connect Quest 3 to phone
   - Enable Developer Mode in app settings

2. **Install Meta Quest Developer Hub**
   - Download from Meta Developer website
   - Connect Quest 3 via USB
   - Enable USB debugging

3. **Configure Unity for Quest 3**
   - In Unity, go to Project Settings > XR Plug-in Management
   - Install Oculus XR Plugin
   - Enable Oculus in Android settings

### 3. Project Import

1. **Copy Project Files**
   - Copy all scripts from `Assets/Scripts/` to your Unity project
   - Copy the `BuildScript.cs` to your project root

2. **Create Scenes**
   - Create three scenes: `PreparationScene`, `IVInsertionScene`, `DocumentationScene`
   - Add scenes to Build Settings

3. **Setup Project Structure**
   - Create folders: `Prefabs`, `Materials`, `Models`, `Audio`, `UI`
   - Import 3D models for medical equipment
   - Create materials using URP shaders

## Building the APK

### 1. Pre-Build Configuration

1. **Check Build Settings**
   - Target Platform: Android
   - Target Architecture: ARM64
   - Scripting Backend: IL2CPP

2. **Verify XR Settings**
   - Virtual Reality Supported: Enabled
   - VR SDKs: Oculus
   - Depth Submission: 24-bit

3. **Configure Player Settings**
   - Company Name: Eslam Idea
   - Product Name: Nurse Training Simulation
   - Package Name: com.eslamidea.nursetraining

### 2. Build Process

1. **Automated Build (Recommended)**
   - In Unity, go to Build > Build Quest 3 APK
   - This will use the `BuildScript.cs` for optimal settings

2. **Manual Build**
   - File > Build Settings
   - Select Android platform
   - Click "Build"
   - Choose output location

### 3. Build Output

The build process will create:
- `EslamIdea-NurseTraining.apk` - Installable APK file
- Build logs and error reports
- Performance metrics

## Deployment

### 1. Sideload to Quest 3

1. **Connect Device**
   - Connect Quest 3 via USB
   - Enable USB debugging in Developer Hub

2. **Install APK**
   - Use ADB: `adb install EslamIdea-NurseTraining.apk`
   - Or use Developer Hub's install feature

### 2. Testing

1. **Launch Application**
   - Find "Nurse Training Simulation" in Quest 3 apps
   - Launch and test all modules

2. **Performance Verification**
   - Check frame rate (target: 90 FPS)
   - Verify hand tracking works
   - Test mixed reality features

## Troubleshooting

### Common Issues

1. **Build Failures**
   - Check Android SDK installation
   - Verify Unity Android module
   - Check package dependencies

2. **Performance Issues**
   - Reduce texture quality
   - Disable unnecessary features
   - Check URP settings

3. **XR Issues**
   - Verify Oculus plugin installation
   - Check device connection
   - Restart Unity and device

### Performance Optimization

1. **Graphics Settings**
   - Use LOD (Level of Detail) for complex models
   - Optimize texture sizes (max 2048x2048)
   - Enable texture streaming

2. **Scripting Optimization**
   - Use object pooling for frequently created objects
   - Minimize garbage collection
   - Use coroutines for heavy operations

## Project Structure

```
Assets/
├── Scripts/
│   ├── Core/           # Main game logic
│   ├── AI/             # Conversational AI system
│   ├── Interaction/    # Hand tracking and VR interaction
│   ├── UI/             # User interface elements
│   ├── Audio/          # Audio management
│   └── Data/           # Performance tracking
├── Scenes/             # Unity scenes for each module
├── Prefabs/            # Reusable 3D objects
├── Materials/          # URP materials and shaders
├── Models/             # 3D models and animations
├── Audio/              # Sound effects and voice lines
└── UI/                 # User interface elements
```

## Next Steps

1. **Customize Content**
   - Add your own 3D models
   - Customize patient scenarios
   - Modify training procedures

2. **Enhance AI**
   - Integrate OpenAI API keys
   - Add more patient personalities
   - Expand conversation scenarios

3. **Performance Monitoring**
   - Review performance reports
   - Optimize based on metrics
   - Add analytics dashboard

## Support

For technical support or questions:
- Check Unity documentation
- Review Meta Quest developer resources
- Consult VR development best practices

## License

This project is developed for educational and training purposes.