# Sheeko Sheeko

A Somali story and word app for children aged 4 to 8. Unity 6.7 (6000.7.1f1), 2D, C#. Works offline.

**What is in it:** 6 original stories that the pictures act out, a picture word book with 100 words in 10 groups, 8 games (find the shadow, sort
into baskets, memory cards, camel run, count the stars, trace the 32 letters, build the word, match), a "what came first?" puzzle after
each story, a camp to decorate with 40 stickers, 3 children on one device, and a grown-ups' area
in English and Somali. No ads, purchases, links, accounts or internet.

**Made to work without voices and without reading**, so a child can play alone. Recordings can be added later, see below.

**Not ready for release yet:** all Somali text needs a native speaker's review, and nothing has been measured
on a real phone. See [what is left](Docs/BEFORE_RELEASE.md).

## First start

1. Install Unity 6.7 (6000.7.1f1) with **Android Build Support** (including OpenJDK and SDK/NDK tools).
2. In Unity Hub choose Add, then this folder, and open it. The first import takes a few minutes.
3. Choose **Sheeko > Set up project**. If it asks for a restart, restart Unity.
4. Open `Assets/Sheeko/Sheeko.unity`. Set the Game view to 1280x720 landscape and press Play.

After the first start, commit the `.meta` files and the `ProjectSettings` folder that Unity made.

## Menus

| Menu | What it does |
|---|---|
| Sheeko > Set up project | Makes the scene, graphics settings, atlases and player settings. Safe to run again. |
| Sheeko > Story editor | Write and change stories, move pictures, hide the star, and set the time of each word in a recording. |
| Sheeko > Check content | Finds missing pictures, broken pages and lines that need review. |
| Sheeko > Export recording script | Writes `Docs/recording-script.csv`. |
| Sheeko > Build test APK | Builds `Builds/SheekoSheeko.apk`. |
| Sheeko > Build store bundle | Builds `Builds/SheekoSheeko.aab` for Google Play. Set your signing key first. |

## Where things are

| Folder | Contents |
|---|---|
| `Assets/Sheeko/Core` | Learning rules, review timing and saves. No Unity code. |
| `Assets/Sheeko/App` | Screens, animation and sound. |
| `Assets/Sheeko/Content` | Words, phrases, stickers, letters, star pictures, the grown-ups' texts and the stories, as JSON. |
| `Assets/Sheeko/Editor` | The menus above. |
| `Assets/Sheeko/Tests` | Tests. Run them in Unity's Test Runner (Edit Mode). |
| `Tools` | Art and sound generators, and the simulator. Unity does not use this folder. |

To run the tests without Unity: `dotnet test Tools/dotnet/Core.Tests.csproj`

## Adding or replacing a story

Open **Sheeko > Story editor**. Type a file name under "New story file" and press Create, or change one of the six stories.
The app shows every file in `Assets/Sheeko/Content/Stories`. To remove a story, delete its file and run Check content.

## Adding voices

Record each line in `Docs/recording-script.csv` as a mono WAV with the exact file name, and put it in `Assets/Sheeko/Audio/Voice`.
The app finds it by name. A line without a file stays silent, its speaker button is hidden, and
a picture helps instead. With a recording, the button comes back and the words light up in time. The listening game appears once all 100 words
are recorded.
For a story page, open the Story editor, press **Set word times**, and tap the space bar as each word starts.
When voices are in, change `aboutVoicesBody` in `parents.json`, which says there are none yet.

More: [before release](Docs/BEFORE_RELEASE.md), [testing](Docs/TESTING.md), [learning and style](Docs/LEARNING_AND_STYLE.md), [Somali review](Docs/SOMALI_REVIEW.md),
[art and sound needed](Docs/ART_AND_SOUND.md), [store and privacy rules](Docs/STORE_AND_PRIVACY.md), [licences](ASSETS_LICENSES.md).
