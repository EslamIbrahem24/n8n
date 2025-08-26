# Eslam Idea: Nurse IV Insertion and Communication Training Simulation

## Project Overview
A high-fidelity, interactive virtual reality training simulation for Meta Quest 3 that trains hospital nurses on IV insertion procedures, patient communication, and professional conduct.

## Features
- **Mixed Reality (MR) Integration**: Uses full-color passthrough for real-world environment integration
- **Conversational AI**: Dynamic patient responses based on user speech input
- **Hand Tracking**: Natural hand interactions for medical procedures
- **Haptic Feedback**: Realistic tactile sensations for medical tools
- **Three Training Modules**: Pre-procedure, IV insertion, and post-procedure documentation

## Technical Requirements
- Unity 2022.3 LTS or newer
- Meta XR SDK for Unity
- Universal Render Pipeline (URP)
- Meta Quest 3 device for testing
- Android Build Support

## Project Structure
```
Assets/
├── Scripts/           # C# scripts for game logic
├── Prefabs/          # Reusable 3D objects
├── Materials/        # URP materials and shaders
├── Models/           # 3D models (patient, medical equipment)
├── Scenes/           # Unity scenes for each module
├── Audio/            # Sound effects and voice lines
├── UI/               # User interface elements
└── XR/               # XR-specific configurations
```

## Setup Instructions
1. Clone this repository
2. Open Unity Hub and add the project
3. Install required packages via Package Manager
4. Configure XR settings for Meta Quest 3
5. Build and deploy to device

## Build Output
The final deliverable is a single, self-contained .apk file optimized for Meta Quest 3 with all necessary permissions and dependencies included.

## Development Status
🚧 **In Development** - Core architecture and module framework being implemented
