# Eslam Idea: Nurse IV Insertion and Communication Training Simulation

A high-fidelity, interactive VR training simulation for Meta Quest 3 that trains hospital nurses on IV insertion procedures, patient communication, and professional conduct.

## Project Overview

This Unity-based VR application provides a complete training experience with three main modules:

1. **Pre-Procedure Preparation (Mixed Reality)** - Workspace setup and patient verification
2. **IV Insertion Procedure (Full VR)** - Core procedure simulation with conversational AI
3. **Post-Procedure Documentation (Mixed Reality)** - Procedure documentation and performance review

## Features

- **Mixed Reality Integration** - Seamless blending of real and virtual environments
- **Conversational AI** - Dynamic patient responses based on user input
- **Hand Tracking** - Natural hand interactions without controllers
- **Haptic Feedback** - Immersive tactile sensations
- **Performance Analytics** - Comprehensive training assessment
- **Quest 3 Optimized** - 90Hz performance with URP rendering

## Technical Requirements

- Unity 2022.3 LTS or later
- Meta XR SDK (Oculus Integration)
- Universal Render Pipeline (URP)
- Meta Quest 3 device
- Android Build Support

## Project Structure

```
Assets/
├── Scripts/           # C# scripts for game logic
├── Prefabs/          # Reusable 3D objects
├── Materials/         # URP materials and shaders
├── Models/           # 3D models and animations
├── Audio/            # Sound effects and voice lines
├── Scenes/           # Unity scenes for each module
├── Settings/         # Project settings and configurations
└── UI/              # User interface elements
```

## Setup Instructions

1. **Clone/Download** this project
2. **Open in Unity** 2022.3 LTS or later
3. **Install Meta XR SDK** via Package Manager
4. **Switch to URP** in Project Settings
5. **Configure Build Settings** for Android
6. **Build APK** for Meta Quest 3

## Build Process

1. Set platform to Android in Build Settings
2. Configure Player Settings for Quest 3
3. Build APK with all scenes included
4. Sideload to Quest 3 device

## Performance Targets

- **Frame Rate**: 90 FPS stable
- **Resolution**: Quest 3 native (2064x2208 per eye)
- **Loading Time**: < 5 seconds per module
- **Memory Usage**: < 4GB total

## AI Integration

The simulation uses OpenAI's Whisper for speech-to-text and GPT-4 for dynamic patient responses, creating realistic conversational training scenarios.

## License

This project is developed for educational and training purposes.
