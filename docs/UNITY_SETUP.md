# Unity setup
Required editor: Unity 6000.3.22f1 LTS (assignment).
1. Clone this repository. In Unity Hub create a VR template project using the required editor in a temporary location. Close the editor and copy its Assets, Packages and ProjectSettings folders into the repository root, including all .meta files.
2. Add the repository root as a project in Unity Hub and open it.
3. Verify XR Plug-in Management, XR Interaction Toolkit, Input System and the XR provider appropriate to the target headset (e.g. OpenXR). Use template-provided versions compatible with the required editor. For Quest standalone, install Android Build Support and configure Android OpenXR; for PC VR configure the desktop provider.
4. Under Project Settings > Editor, use Visible Meta Files if the option is exposed and Force Text asset serialization. Keep all .meta files.
5. Test the template XR Origin, controller tracking, grabbing and locomotion on the headset. Save a baseline scene before adding game logic.
6. Commit Assets, Packages (including lock file), ProjectSettings and documentation. Do not commit generated caches or builds.

## Suggested folders under Assets
Scenes, Scripts, Prefabs, Materials, Models, Audio, UI. Create these in Unity so metadata is generated.
## Development order
- Confirm the approved educational game proposal and target headset.
- Create a simple playable scene and validate VR input.
- Implement the core educational interaction, feedback and progression.
- Add visuals, instructions, audio and accessibility/comfort improvements.
- Test on device and conduct the student demo.
- Capture screenshots/video and complete report and showcase.
