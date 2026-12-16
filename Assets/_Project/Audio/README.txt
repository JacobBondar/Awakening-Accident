Awakening Accident - Audio
==========================

[עברית]

איפה לשים קבצים
- מוזיקה ואווירה (לולאות ארוכות): Assets/_Project/Audio/Music/
- אפקטים קצרים (צעדים וכו'): Assets/_Project/Audio/SFX/
- פורמטים: ‎.wav או ‎.ogg (גם ‎.mp3 עובד). למוזיקה ארוכה: ב-Inspector של הקובץ, Load Type = Streaming.
- רק קבצים שמותר לנו להשתמש בהם (יצירה של הצוות או CC0). רשמו את הקרדיט בקובץ Assets/_Project/Text/Credits.txt.

איך מחברים ללילה
1. ב-Project פתחו את Assets/_Project/Nights ובחרו לילה (Night1_70s ... Night6_20s, Night7_Accident).
2. ב-Inspector, תחת Audio, גררו את הקובץ לשדה music (מוזיקה) ו/או ambience (אווירה ברקע).
3. Play. במעבר בין לילות יש crossfade של 2 שניות. שדה ריק = שקט, בלי שגיאה.
   אם לשני לילות יש אותו קליפ, הוא ממשיך לנגן בלי לקפוץ להתחלה.

צעדים
- בחרו PlayerCapsule בסצנה Game, ברכיב Footsteps גררו קבצים מ-Audio/SFX לרשימה clips (אחד או יותר, נבחר באקראי).
- בלי קבצים = שקט. אין צעדים כשרוכבים על האופניים.

עוצמות ואפשרויות
- האובייקט MusicPlayer בסצנה: musicVolume, ambienceVolume, crossfadeSeconds.
- monitorBeep: צפצוף מוניטור שקט מאוד (880Hz כל שנייה) מתחת לכל הלילות, כרמז לבית החולים. מכבים בתיבת הסימון. ברירת מחדל: פועל.
- הצפצוף של הסוף (880Hz כל 0.85 שנ') נמצא באובייקט Ending (רכיב EndingSequence).
- את הצפצופים יוצר הקוד, לא צריך קבצים בשבילם.


[English]

Where to put files
- Music and ambience (long loops): Assets/_Project/Audio/Music/
- Short sound effects (footsteps etc.): Assets/_Project/Audio/SFX/
- Formats: .wav or .ogg (.mp3 also works). For long music, set Load Type = Streaming in the file's Inspector.
- Only files we are allowed to use (made by the team, or CC0). Add the credit to Assets/_Project/Text/Credits.txt.

How to assign them to a night
1. In the Project window open Assets/_Project/Nights and select a night (Night1_70s ... Night6_20s, Night7_Accident).
2. In the Inspector, under Audio, drag the file into the "music" field and/or the "ambience" field.
3. Press Play. Switching nights crossfades over 2 seconds. An empty field = silence, no error.
   If two nights use the same clip, it keeps playing without restarting.

Footsteps
- Select PlayerCapsule in the Game scene; in the Footsteps component drag files from Audio/SFX into "clips" (one or more, picked at random).
- No files = silent. No footsteps while riding the bike.

Volumes and options
- The MusicPlayer object in the scene: musicVolume, ambienceVolume, crossfadeSeconds.
- monitorBeep: a very quiet monitor beep (880 Hz every second) under all nights, a hint of the hospital. Untick to turn it off. Default: on.
- The ending's beep (880 Hz every 0.85 s) is on the Ending object (EndingSequence component).
- The beeps are generated in code; no files are needed for them.
