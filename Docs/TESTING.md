# Testing

## In Unity (10 minutes)

1. Run the tests: Window > General > Test Runner > Edit Mode > Run All. All should pass.
2. Run **Sheeko > Check content**. Expect 0 errors. Missing voice files show as warnings.
3. Press Play. Add a child, read a story, play each game, decorate the camp, and open the grown-ups' area.
4. Stop and press Play again. The child, stickers and camp should still be there.
5. Delete the child under Settings. After a restart the child must still be gone.
6. Tap very fast, tap with two fingers, and press Escape (Android's back button) on every screen.

## Without Unity

- `dotnet test Tools/dotnet/Core.Tests.csproj` runs the tests.
- `dotnet run --project Tools/preview -- shots <folder>`, then `node Tools/preview/draw.js <folder>`, draws every screen.
- Put `SHEEKO_VOICES=1` in front of the last two commands to try the app as if every line were recorded.
- `dotnet run --project Tools/preview -- check` plays every game to the end at every size, and leaves at once: the sticker must still come.
- `dotnet run --project Tools/preview -- monkey 30000` plays like a child who taps and drags everywhere, and restarts the app now and then.

## On the phone

| Check | Target | How |
|---|---|---|
| Cold start | under 4 seconds | Close the app fully, open it, use a stopwatch |
| Smoothness | 60 fps on a mid-range phone, 30 fps on a 2 GB phone | Development Build with the Unity Profiler |
| Tap response | under 100 ms | Film the screen in slow motion and count the frames |
| Size | under 100 MB | Size of the APK |
| Interruptions | nothing lost | Take a call, lock the phone, or force close in the middle of a story |
| Offline | everything works | Aeroplane mode |
| Tracing | the line follows the finger | Trace a few letters, slowly and fast |
| Camp | stickers follow the finger | Drag with one finger while another rests on the screen |
| Back button | goes back one screen | Press it on every screen |
| Notch and corners | nothing hidden | Turn the phone both ways round |
| Reduced motion | calmer movement | Turn off animations in Android's accessibility settings |

## With a child

A parent sits beside the child. Use your own phone, and do not film the child or write down their name.

1. Say only: "This is a story app. Show me how it works." Then wait. Do not point.
2. Watch: do they find the start button, tap the pictures, and turn the pages without help?
3. In the games: do they understand what to tap? When they pick a wrong word, do they try again or give up?
4. Stop when the child wants to stop. Five to ten minutes is enough.
5. Afterwards, hold up something like a cup of water and ask "Waa maxay?" ("What is it?").

Write down where they got stuck, where they smiled, and any word they said out loud. Three children will show most of the big problems.
Try it without helping: the app should work for a child who cannot read. After 2 to 3 quiet seconds a piece shows the move by itself; does the child copy it?
