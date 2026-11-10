=======================================================
TypeStrike — Custom Audio & Sound Effects Guide
=======================================================

1. CUSTOM BACKGROUND MUSIC (.mp3 / .wav / .ogg):
   - Drag your music file into this "Assets/Audio/" folder.
   - Select "GameManager" in the Hierarchy.
   - Drag your file into:
     Inspector > Audio Manager (Script) > Custom Music Clip

2. CUSTOM GAME OVER SOUND (.mp3 / .wav):
   - Drag your defeat sound, sad horn, or crash sound into this folder.
   - Select "GameManager" in the Hierarchy.
   - Drag your file into:
     Inspector > Audio Manager (Script) > Game Over Clip

3. CUSTOM GAME WON (VICTORY) SOUND (.mp3 / .wav):
   - Drag your victory fanfare or level clear sound into this folder.
   - Select "GameManager" in the Hierarchy.
   - Drag your file into:
     Inspector > Audio Manager (Script) > Victory Clip

NOTE: If any of these slots are left empty, TypeStrike automatically plays its
built-in procedural retro synthwave music and arcade victory/defeat sound effects!
