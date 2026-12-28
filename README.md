<div dir="rtl">

# השוד המושלם: קוד המשחק | PERFECT HEIST – Code

**קוד המשחק (Unity)** בקורס פיתוח משחקי מחשב. התחיל כאב טיפוס במטלה 4 (תהליך הליבה, פיסיקה וארכיטקטורה, בהמשך לרמת המדריך ממטלה 3), ובמטלה 5 נוסף לו אירוע חי (Live Ops). כל מסמכי העיצוב נמצאים במאגר [Perfect-Heist-Design](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design).
**חברי הצוות:** כפיר נזרי, אביתר אהרון.

> **השוד מתחיל בתוכנית טובה, לא במרוץ נגד השעון.**

| | |
|---|---|
| **לשחק בדפדפן** | **[kfir-and-evyatar.itch.io/perfect-heist-prototype](https://kfir-and-evyatar.itch.io/perfect-heist-prototype)** (גם בטלפון, לרוחב) |
| **מטלה 9: משחק לשני שחקנים** | [לשחק באונליין ב־itch.io](https://kfir-and-evyatar.itch.io/perfect-heist-prototype), [ההסבר המלא](#מטלה-9-משחק-שיתופי-לשני-שחקנים) (בהמשך הקובץ), [הקוד בענף assignment-9-multiplayer](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Code/tree/assignment-9-multiplayer) |
| **מטלה 8, חלק א': עיצוב דינמי** | [dynamic.md (במאגר העיצוב)](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design/blob/main/dynamic.md) |
| **מטלה 8, חלק ג': בדיקות עם שחקנים** | [Assignment-8-Part-C.pdf](Assignment-8-Part-C.pdf) |
| **מטלה 7, חלק ב': שאלות לבדיקות המשחק** | [Assignment-7-Part-B.md](Assignment-7-Part-B.md) |
| **מטלה 7, חלק ג': בוטים ותוצאות** | [Assignment-7-Part-C.md](Assignment-7-Part-C.md), [יומן 90 ההרצות](Assignment-7-Playtest-Results.txt) |
| **רכיבים דרמטיים (מטלה 5)** | [dramatic-elements.md (במאגר העיצוב)](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design/blob/main/dramatic-elements.md) |
| **לשחק בעלילה (Twine)** | **[גרסת הדפדפן של הסיפור](https://kfir-and-evyatar-game-dev.github.io/Perfect-Heist-Design/twine/perfect-heist-story.html)**, [קובץ המקור](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design/blob/main/twine/perfect-heist-story.twee) |
| **אירוע חי (Live Ops) ואיך בודקים אותו** | [מטלה 5: בדיקת האירוע החי](#מטלה-5-בדיקת-האירוע-החי-live-ops) (בהמשך הקובץ) |
| **הרצה, תרשים מחלקות והחלטות ארכיטקטורה** | [מטלה 4: הרצה וארכיטקטורה](#מטלה-4--הרצה-וארכיטקטורה) (בהמשך הקובץ) |
| **תכנון הרמות של המשחק הזה** | [Level_Design.md: השוד המושלם](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design/blob/main/Level_Design.md), עם מפות ותרשימים |
| **הגרסה של מטלה 3 (רמת המדריך)** | [itch.io](https://kfir-and-evyatar.itch.io/perfect-heist-guide-level), [סרטון מהטלפון](https://youtu.be/fIYPyt7VN1s) |


### מטלה 9: משחק שיתופי לשני שחקנים

הוספנו למשחק מצב **שיתופי (co-op)** ברשת, בעזרת **Photon Fusion 2.1.4 (Shared Mode)**. שני שחקנים, כל אחד במחשב שלו, מחלקים ביניהם את הצוות, מתכננים יחד ומבצעים שוד אחד משותף. שניהם מנצחים או נכשלים יחד.

**למה שיתופי?** הליבה של המשחק היא תיאום בין שודדים: אחד מכבה מצלמה בדיוק כשהשני עובר. כשכל שחקן מתכנן רק חלק מהצוות, התיאום הזה נעשה בין אנשים.

**[לשחק ב־itch.io](https://kfir-and-evyatar.itch.io/perfect-heist-prototype)** · הקוד בענף [`assignment-9-multiplayer`](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Code/tree/assignment-9-multiplayer), נפרד מהמשחק לשחקן יחיד שב־`main`.

#### איך מתחילים משחק

1. שני השחקנים פותחים את המשחק ולוחצים **Online co-op** במסך הבית. אין צורך בחשבון.
2. שניהם בוחרים **אותו שלב**. לכל שלב יש חדרים משלו, וקוד של חדר אחד לא פותח חדר בשלב אחר.
3. שחקן אחד לוחץ **Create room** ושולח לשני את הקוד בן 8 התווים.

![פתיחת חדר וקבלת קוד](Docs/screenshots/online-room.png)

#### איך מצטרפים

השחקן השני בוחר את אותו שלב, מקליד את הקוד ולוחץ **Join room**. קוד שגוי או קוד של שלב אחר מציג הסבר, וחדר מלא לא מקבל שחקן שלישי.

![הצטרפות עם קוד](Docs/screenshots/online-join.png)

#### מה עושים יחד

**בחירת הצוות.** כל דמות שייכת לשחקן אחד, והבחירה מופיעה מיד אצל השני. כששניהם לוחצים **Ready** נכנסים לתכנון.

| שלב | גודל הצוות | חלוקה |
|---|---|---|
| Jewelry Store | 2 | דמות אחת לכל שחקן |
| Museum | 3 | שתיים למי שבוחר דמות שנייה ראשון, אחת לשני |
| Bank | 4 | שתי דמויות לכל שחקן |

![בחירת הצוות המשותפת](Docs/screenshots/online-crew.png)

**התכנון.** כל שחקן נותן פקודות לדמויות שלו בלבד, ורואה את התוכנית של השותף מתעדכנת. הפס העליון מציג את השודדים שלך, את הסטטוס שלך ואת הסטטוס של השותף. לחיצה על **READY** מודיעה שסיימת, ו־**CANCEL** מחזיר לתכנון כל עוד השותף לא מוכן.

![התכנון המשותף וסטטוס השחקנים](Docs/screenshots/online-planning.png)

**הפריצה.** כששניהם מוכנים, השוד מתחיל בשני המחשבים יחד ושניהם מקבלים אותה תוצאה. אחרי כישלון חוזרים לתכנון באותו חדר. אם שחקן מתנתק, השני מקבל הודעה.

![הפריצה המשותפת](Docs/screenshots/online-run.png)

#### איך זה עובד

| קובץ | תפקיד |
|---|---|
| `OnlineHeistRoom.cs` | פתיחת חדר והצטרפות אליו ב־Fusion |
| `OnlineCrewSelection.cs`, `CrewShare.cs` | חלוקת הדמויות וחוקי החלוקה |
| `HeistCoop.cs` | שיתוף התוכניות, המוכנות, זמן ההתחלה והתוצאה |
| `OnlineCrewPlan.cs` | הפיכת תוכנית להודעה, ובדיקה של כל הודעה שמתקבלת |
| `OnlineStatusBar.cs`, `HeistMenu.cs` | פס הסטטוס, והעיצוב המשותף למסך הבית ולמסך האונליין |
| `WindowsPhotonWebSocket.cs` | החיבור המאובטח ל־Photon בגרסת Windows |

- **שולחים תוכניות, לא תנועה.** שעון ההרצה של המשחק דטרמיניסטי: אותה תוכנית נותנת תמיד אותה תוצאה. לכן מספיק להעביר את הפקודות (ב־`SendReliableDataToPlayer`), וכל מחשב מריץ את השוד בעצמו.
- **מארח אחד מחליט.** השחקן שהוא ה־Shared Mode Master Client מאשר את בחירת הצוות, קובע את ה־Tick שבו שני הצדדים מתחילים, ושולח את התוצאה הסופית.
- **מגבלה ידועה:** תוצאות של משחק אונליין לא נשמרות בחשבון הענן ממטלה 8.

#### הרצה מהקוד

1. מורידים את [Photon Fusion 2.1.4](https://doc.photonengine.com/fusion/v2/getting-started/sdk-download) ומייבאים אותו לפרויקט. ה־SDK לא נמצא ב־git.
2. מדביקים Fusion App ID ב־**Tools → Fusion → Fusion Hub → Welcome**. שני השחקנים צריכים אותו App ID.
3. בונים דרך **Tools → Perfect Heist → Build Online Co-op**, ל־WebGL או ל־Windows.

### מטלה 8, חלק ב׳ — התחברות ושמירה בענן

המשחק משתמש ב־Unity Authentication (שם משתמש וסיסמה) וב־Unity Cloud Save. במסך הראשי אפשר ליצור חשבון חדש או להתחבר לחשבון קיים. כל חשבון מקבל מזהה שחקן נפרד.

בסיום כל הרצה (הצלחה או כישלון) נשמרת רשומה תחת המפתח run_ עם מזהה ייחודי. הרשומה כוללת שלב, זמן UTC, הרכב צוות, מספר ניסיון, משך הרצה בשניות, הצלחה, אזעקה, כוכבים וסיבת הסיום. השלמת המדריך, צפייה בסיפור הפתיחה ודילוג על המדריך נשמרים גם בנפרד (tutorial_completed, opening_seen, guides_skipped). בכניסה לחשבון הכול נטען: מהרשומות מחושבים לכל שלב הדירוג הטוב ביותר ומספר הניסיונות, שמוצגים בתפריט, והצוות האחרון, שמסומן מראש במסך בחירת הצוות. הנתונים נשמרים בשירות Cloud Save וניתנים לצפייה תחת Player Management בלוח הבקרה של Unity. השמירה כוללת טעינה חוזרת להשוואת הערכים שנשמרו. אם הרשת אינה זמינה, הרשומות ממתינות מקומית עבור החשבון ונשלחות מחדש כשחוזרים לתפריט או מתחברים שוב.
**בדיקת ענן אמיתית (20.12.2026):** בדיקת Unity PlayMode המפורשת CloudAccountTests.RegisterSaveSignOutAndRestore עברה בהצלחה. נוצר חשבון בדיקה, נשמרו ניסיון כושל וניסיון מוצלח, הוחזרו הנתונים מהשרת, בוצעה התנתקות וכניסה מחדש, והתקדמות המדריך נטענה מהענן. בלוח הבקרה הופיעו ארבע רשומות (שם משתמש, השלמת מדריך ושתי רשומות ניסיונות). חשבונות ששמם מתחיל ב־test_ מיועדים לבדיקה טכנית.

**צילומי מסך:**

מסך הכניסה. אותם שדות משמשים להתחברות (Sign in) וליצירת חשבון חדש (Create account):

![מסך ההתחברות וההרשמה](Docs/screenshots/login-screen.png)

התחברות לחשבון קיים. הסיסמה מוסתרת:

![התחברות עם שם משתמש וסיסמה](Docs/screenshots/login-filled.png)

התפריט אחרי ההתחברות. ההתקדמות נטענה מהענן, ולמעלה מופיע שם המשתמש ואישור השמירה:

![התפריט עם ההתקדמות מהענן](Docs/screenshots/menu-after-login.png)

הנתונים של `user2` ב־Unity Cloud Save:

![Unity Cloud Save](Docs/screenshots/cloud-save-data.png)

[לוח נתוני השחקנים ב־Unity Cloud](https://cloud.unity.com/organizations/18968534173523/projects/a7de7028-521f-4a08-abe0-de9f2aa63c31)

### מטלה 8, חלק ג׳ — בדיקות משחק אנושיות

[דוח בדיקות המשחק (PDF)](Assignment-8-Part-C.pdf): מי שיחק, הביצועים לפי נתוני הענן, התשובות לשאלון, השיפורים והמסקנות.

### מטלה 7: ארבע הרמות והיכולות של כל הדמויות

כל ארבע הרמות משחקות על אותה מפה, וההבדל ביניהן בא מנכס `DifficultySettings` (בתיקייה `Assets/Settings/Difficulty`), שכל סצנה מצביעה עליו:

| רמה | צוות | רדיוס מצלמה | זמן עד תפיסה אחרי אזעקה | מגבלת זמן | הכספת |
|---|---|---|---|---|---|
| מדריך | 2 | 2 | גילוי פוסל מיד | אין | אין כספת |
| חנות התכשיטים (קלה) | 2 | 3 | 15 שנ' | אין | פורצים (הפורץ: 4 שנ') |
| המוזיאון (בינונית) | 3 | 4.5 | 8 שנ' | אין | קוד מפוצל: חצי במסוף וחצי בפתק |
| הבנק (קשה) | 4 | 4.5 | 5 שנ' | 55 שנ' | חידת צבעים, דלת כפולה עם שני פאנלים, סורג על פתח האוורור |

**היכולות (כל פקודה נכנסת לציר הזמן):**
- **כולם:** הליכה, המתנה, הרמת היהלום, פריצת מנעול (לאט), שימוש במסוף האבטחה (מכבה את כל הלייזרים לתמיד), פתיחת הכספת, ולחיצה על פאנל של הדלת הכפולה (שני פאנלים בשני חדרים, ושתי דמויות לוחצות עליהם בהפרש של עד שנייה).
- **ההאקר:** כיבוי מצלמה.
- **הפורץ:** פורץ מנעולים וכספת מהר פי 2–3.
- **הטכנאי:** פותח דלת שירות וסורג, ומכבה לייזר לכמה שניות.
- **המתחזה:** מסיחה את דעתו של שומר. הוא עוצר, מסתכל רק עליה ולא רואה אף אחד אחר.
- **המתגנב:** היחיד שעובר בפתח האוורור.

**תזמון בין הדמויות:** דלת שדמות אחת פותחת נפתחת לכל הצוות מאותה שנייה (`PlanLayout.cs` מחשב את זה מכל התוכניות יחד). פקודה שאי אפשר לבצע נדחית עם הסבר, ופקודה ששינוי מאוחר שבר נצבעת באדום.

**הכספת עם קוד:** לחיצה על "Open safe" פותחת חלון עם מקלדת ועם הרמזים. רמז מופיע רק אם מישהו מהצוות הרים אותו (Pick up ליד הפתק או המסך) מוקדם יותר בתוכנית. הצוות מדבר בקשר, והפתק נכנס לכיס של מי שהרים אותו. הפקודה נכנסת לציר הזמן אחרי DONE גם אם הקוד שגוי, וקוד שגוי מפעיל אזעקה.

**גרפיקת פעולות:** בזמן פעולה הדמות מסתכלת על מה שהיא עובדת עליו, מופיעים ניצוצות במקום העבודה (או בועת דיבור כשהמתחזה מדברת עם שומר), ומעל הראש מופיעים שם הפעולה ופס התקדמות. מנעול שנפרץ רועד, וסורג שמוברג מתכווץ ומסתובב (`ActionFx.cs`, `Door.cs`).

**אזעקה ודירוג:** מחוץ למדריך, גילוי מפעיל אזעקה: כל השומרים רצים למקום, ולצוות יש כמה שניות להגיע לרכב. ניצחון בלי אזעקה עד 5 ניסיונות = 3 כוכבים, עם אזעקה = 2, יותר מ־5 ניסיונות = 1.

**האותיות במפה (`MapBuilder`):** `#` קיר, `P` נקודת התחלה, `X` רכב, `$` יהלום, `&` מצלמה, `1`–`3` שומר, `L` דלת נעולה, `S` דלת שירות, `V` פתח אוורור, `G` סורג, `Z` לייזר, `T` מסוף, `W` דלת כפולה, `p` פאנל של הדלת הכפולה, `E` יציאה שנפתחת רק מבפנים.

**תוכניות פתרון (`Assets/Tests/PlayMode/SolutionPlanTests.cs`):** לכל שלב יש תוכנית שמנצחת בלי אזעקה (3 כוכבים), כבדיקת PlayMode שעוברת בתפריטים, בוחרת צוות, ממלאת את ציר הזמן ולוחצת Run. חנות התכשיטים: טכנאי ומתגנב בדרך האחורית (34 שנ'). המוזיאון: מתחזה, פורץ והאקר בדרך הראשית, דרך משרד האבטחה והמסוף. הבנק: ארבעה, בדרך האחורית, כשהמתחזה מחזיקה את G3 במחסן וההאקר מכבה את מצלמות המסדרון בסבבים (בתוך 55 השניות). כל הבדיקות עוברות: 41 ב־EditMode ו־5 ב־PlayMode.

**ראייה:** דלת סגורה חוסמת את הראייה של שומרים ומצלמות, ומשבצת שנמצאת בדיוק על קצה הרדיוס של מצלמה נחשבת מחוץ לטווח.

**אירועים לבדיקות:** `RunClock` מפרסם `OnRunStarted`, `OnRunEnded`, `OnAlarm`, `OnDiamondTaken`, `OnDoorOpened`, `OnSafeOpened` ו־`OnBoarded`. הבדיקות והבוטים מאזינים להם, וקוד המשחק לא מכיר את הבדיקות.

### מטלה 6 — פתיחה ומפות

פתחו את `Assets/Scenes/Opening.unity` ב־Unity 6000.3.27f1 ולחצו **Play** (בגרסת הדפדפן הפתיחה מופיעה בכניסה הראשונה, וכפתור **Story** בתפריט מציג אותה שוב).

**א1 · תהליך הפתיחה (כ־30 שניות).**

1. **קומיקס מונפש של סיפור הרקע:** חמישה איורים, כל אחד עם תנועת מצלמה איטית, מעבר דהייה וכיתוב: העיר הייסטרפורט, יד שמחליפה את היהלום "לב הייסטרפורט" בזיוף, כותרת העיתון על מעצר סופי אלברז, קושובייב מחזיק את היהלום האמיתי במשרד, והצוות במחבוא המתפרק כשהמכתב מגיע.
2. **המכתב של סופי** נכתב מילה אחר מילה בכתב יד על דף מהכלא, ומסביר לשחקן את המטרה: לנקות את שמה ולהתחיל באימון במוסך.
3. **המדריך:** בחרו **Tutorial**. **Rehearse** פותח את אימון המוסך, וחץ מונפש מצביע על ההאקר. אחרי בחירת ההאקר והמתגנב, **Start planning** פותח את המפה. ההדרכה מלמדת לתזמן את כיבוי המצלמה, לתכנן איסוף וחילוץ ולצפות בביצוע המשותף בלחיצה על **RUN**.

- לחיצה על המסך עוברת לאיור הבא או משלימה את המכתב. **Skip** מדלג לתפריט.
- ב־Inspector של `Opening Screen` (בסצנה `Opening`) אפשר לשנות לכל איור את התמונה, הכיתוב, המשך, הזום ונקודת המיקוד, וגם את טקסט המכתב, מהירות הכתיבה, הפונט וצבע הדיו.
- [רכיב הפתיחה](Assets/Scripts/UI/OpeningScreen.cs#L12), [רשימת האיורים](Assets/Scripts/UI/OpeningScreen.cs#L43), [טקסט המכתב](Assets/Scripts/UI/OpeningScreen.cs#L60), [אנימציית האיורים והכתיבה](Assets/Scripts/UI/OpeningScreen.cs#L190), [כתיבה מילה אחר מילה](Assets/Scripts/Core/OpeningMath.cs#L72), [הצגה רק בכניסה הראשונה](Assets/Scripts/Game/PlayerProgress.cs#L19), [כפתור Story](Assets/Scripts/UI/MainMenuScreen.cs#L61).
- המדריך: [תדריך והכוונת הצוות](Assets/Scripts/UI/TeamSelectScreen.cs#L47), [חץ והילה](Assets/Scripts/Tutorial/GuideOverlay.cs#L82), [הדרכת המפה וציר הזמן](Assets/Scripts/Tutorial/TutorialDirector.cs#L56).
- האיורים נוצרו בעזרת Gemini לפי תיאור הסיפור במסמך [dramatic-elements.md](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design/blob/main/dramatic-elements.md). פונט כתב היד הוא [Caveat](https://github.com/googlefonts/caveat) ברישיון OFL ([רישיון](Assets/Resources/Fonts/Caveat-OFL.txt)).

**א2 · מפות.** כל ארבע הבחירות זמינות מהתפריט הראשי. בחרו שוד, הוסיפו את גודל הצוות הנדרש ולחצו **Start planning**. לחיצה על דמות פותחת ציר זמן שאפשר לגרור כדי לצפות בסיור השומרים.

| רמה | סצנה | הבדלים במפה |
| --- | --- | --- |
| קלה, חנות תכשיטים | [JewelryStore](Assets/Scenes/JewelryStore.unity) | 2 דמויות, 2 שומרים, 2 מצלמות, מסוף אבטחה ולייזר |
| בינונית, מוזיאון | [Museum](Assets/Scenes/Museum.unity) | 3 דמויות, מצלמה ושומר נוספים במסדרון השירות, קוד המחולק בין המסוף למחסן |
| קשה, בנק | [Bank](Assets/Scenes/Bank.unity) | 4 דמויות, מצלמה רביעית, סיור מהיר יותר במסדרון, דלת כפולה, שני לוחות, סורג וחידת ציורים |

- המפות משתמשות בתוכנית המבנה המשותפת מהשרטוטים של מטלה 4, עם צבע לכל חדר ופריסת עצמים נפרדת לכל קושי. ב־Inspector ערכו את `Layout` ו־`Room Layout` ב־Grid, את רשימת `Fixtures` ואת ההגדרות של המצלמות והסיורים ב־Level. [תפריט](Assets/Scripts/UI/MainMenuScreen.cs#L83), [בניית Tilemap](Assets/Scripts/World/MapBuilder.cs#L198), [רצפה מרוצפת](Assets/Scripts/World/MapBuilder.cs#L172), [צבעי חדרים](Assets/Scripts/World/HeistMapFixtures.cs#L113), [יצירת דמויות ואבטחה](Assets/Scripts/World/LevelSpawner.cs#L103).
- **עצמים:** שלטי חדרים, דלת נעולה, דלת כספת, שער כפול, פתח אוורור, מסוף מחשב, לוחות בקרה, פתקים עם רמזים וציורים. לכל עצם יש תמונה, אזור Trigger, ואפשר לקבוע ב־Inspector את התמונה, הגודל, התווית והאורות שלו. בבנק, הציורים בגלריה צבעוניים בלבד, ופתק בחדר המחשב מגלה איזו ספרה מתאימה לכל צבע. [הגדרות עצם](Assets/Scripts/World/HeistMapFixtures.cs#L18), [יצירת עצם](Assets/Scripts/World/HeistMapFixtures.cs#L135).
- **אנימציות:** הלייזר פועם, נורות מהבהבות על השער והלוחות, מסך המחשב זוהר ([אנימציית העצמים](Assets/Scripts/World/HeistMapFixtures.cs#L243)). הדמויות והשומרים מוצגים מלפנים, מאחור ומהצד לפי כיוון ההליכה, עם צעדים ([WalkAnimator](Assets/Scripts/Actors/WalkAnimator.cs#L10), [בחירת התמונה](Assets/Scripts/Actors/WalkAnimator.cs#L45), [כיוון הדמויות](Assets/Scripts/Actors/Character.cs#L89)). שומר שמגיע לסוף המסלול עוצר ומסתובב במשך שנייה, ושדה הראייה מסתובב איתו ([מסלול השומר](Assets/Scripts/Actors/Guard.cs#L93), [הסיבוב](Assets/Scripts/Core/WalkMath.cs#L35)).
- **מפות גדולות על מסך קטן:** גלגלת או צביטה מקרבות עד פי 6, גרירה מזיזה את המפה, ו־**Fit map** מחזיר לתצוגה המלאה ([זום וגרירה](Assets/Scripts/UI/CameraPanZoom.cs#L11), [התאמת המצלמה](Assets/Scripts/UI/CameraFit.cs#L58)). כשיש הרבה דמויות, שורות ציר הזמן מתקצרות כדי שכולן ייכנסו ([גובה שורה](Assets/Scripts/UI/PlanningUI.cs#L372)).
- תכנון תנועה, תצוגה מקדימה ושוד בסיסי זמינים דרך מנגנון ההרצה הקיים. חוקי הכספת, הלייזר, טיימר ה־55 שניות ויכולות הצוות הייעודיות מתועדים בתכנון הרמות ומיועדים לשלב המשחק המלא.
- דמויות הפורץ, המתחזה והטכנאי ודפי ההליכה של כל הדמויות נוצרו בעזרת Gemini, באותו סגנון של הדמויות הקיימות.

**בדיקות יחידה.** ב־**Window → General → Test Runner**:

| לשונית | קובץ | מה נבדק |
| --- | --- | --- |
| EditMode | [GridMathTests](Assets/Tests/EditMode/GridMathTests.cs) | חיפוש המסלול הקצר ביותר (BFS) סביב קירות, חדר סגור, קירות דקים וקו הראייה של השומרים ([GridMath](Assets/Scripts/Core/GridMath.cs#L30), [קו ראייה](Assets/Scripts/Core/GridMath.cs#L88)) |
| EditMode | [WalkMathTests](Assets/Tests/EditMode/WalkMathTests.cs) | בחירת התמונה לפי כיוון, סיבוב השומר דרך הצד, החלפת הצעדים |
| EditMode | [OpeningMathTests](Assets/Tests/EditMode/OpeningMathTests.cs) | דהייה וזום של האיורים, כתיבת המכתב מילה אחר מילה |
| EditMode | [CameraMathTests](Assets/Tests/EditMode/CameraMathTests.cs) | הזום והגרירה לא יוצאים מגבולות המפה ([CameraMath](Assets/Scripts/Core/CameraMath.cs#L13)) |
| PlayMode | [AssignmentSixTests](Assets/Tests/PlayMode/AssignmentSixTests.cs#L9) | התפריט, ההכוונה בבחירת הצוות, טעינת שלוש המפות עם העצמים שלהן, ועצירת השומר במחסן |

החישובים הלא טריוויאליים נמצאים ב־`Assets/Scripts/Core` (ספריית `PerfectHeist.Core`), כדי שאפשר יהיה לבדוק אותם בלי להריץ סצנה. כל 36 הבדיקות עוברות.

### מטלה 5: בדיקת האירוע החי (Live Ops)

המשחק מוריד בכל הפעלה את קובץ ההגדרות **[liveops/config.json](liveops/config.json)** מ־GitHub Pages ‏([LiveConfigLoader.cs](Assets/Scripts/Game/LiveConfigLoader.cs)). כרגע פעיל בו האירוע **"Faulty Cameras Weekend"**: מערכת המצלמות של "קושובייב אבטחה" קרסה, ולכן המצלמות רואות פחות והפריצה אליהן מחזיקה יותר זמן.

**מה רואים כשהאירוע פעיל:**
1. בתפריט הראשי, מעל שמות היוצרים, מופיע באנר זהוב: `LIVE EVENT: Faulty Cameras Weekend. Cameras see less, hacks last longer!`
2. בשלב ההדרכה, העיגול האדום של המצלמה קטן מ־2 תאים לתא אחד (`cameraRadiusMultiplier: 0.5`).
3. הבלוק "Camera off" בציר הזמן של ההאקר נמשך 12 שניות במקום 8 (`cameraOffBonusSeconds: 4`).

**מה משנים בקובץ:**

| מה רוצים | מה משנים ב־`liveops/config.json` | מה רואים |
|---|---|---|
| לכבות את האירוע | `"forceActive": false` (חלון התאריכים של האירוע הוא 4–7.6.2027, כך שעד אז הוא לא יופעל לבד) | הבאנר נעלם, הרדיוס חוזר ל־2, "Camera off" חוזר ל־8 שניות |
| לכבות לגמרי | `"eventId": ""` | אותו דבר, בלי קשר לתאריכים |
| מצלמות חזקות במקום חלשות | `"cameraRadiusMultiplier": 1.5` | העיגול האדום גדל ל־3 תאים |
| הפעלה רק לפי תאריך | `"forceActive": false` ותאריכים אחרים ב־`startUtc` / `endUtc` (UTC), למשל תאריך של היום | האירוע מופיע רק בטווח התאריכים |

**דרך 1: בדיקה עצמאית ב־Unity (לא צריך הרשאות לריפו).**
1. מורידים את הריפו (`git clone` או Code ← Download ZIP) ופותחים אותו ב־Unity 6000.3.27f1.
2. פותחים את הסצנה `Assets/Scenes/MainMenu.unity` ולוחצים **Play**: הבאנר מופיע, וב־Console כתוב `Live config v1 loaded. Event 'faulty-cameras-weekend' active: True.`
3. עוצרים את Play, פותחים בעורך טקסט את `liveops/config.json` (בתיקייה הראשית של הריפו, לא בתוך Assets) ומשנים ערך מהטבלה, למשל `"forceActive": false`. שומרים.
4. לוחצים שוב **Play**: ב־Console כתוב `active: False`, הבאנר לא מופיע, ובהדרכה המצלמה חוזרת לגודל הרגיל.

בעורך המשחק קורא את הקובץ ישירות מהתיקייה (`LiveConfigLoader.UseLocalFileInEditor`), ולכן אין צורך ב־push או ב־build. זה אותו קוד שרץ ב־itch, רק שהקובץ מגיע מהדיסק ולא מהאינטרנט.

**דרך 2: בגרסה החיה ב־itch (למי שיש הרשאת כתיבה לריפו).**
משנים את `liveops/config.json` ב־GitHub (אפשר גם בעריכה ישירה באתר, בעיפרון), עושים commit, מחכים דקה־שתיים ש־GitHub Pages יתעדכן ומרעננים את [דף המשחק ב־itch](https://kfir-and-evyatar.itch.io/perfect-heist-prototype). המשחק מוסיף לכתובת `?t=<זמן>` כדי לא לקבל עותק ישן. אם ההורדה נכשלת, המשחק ממשיך בלי אירוע וכותב אזהרה ל־Console. אם תרצו לראות את זה בלי הרשאות, כתבו לנו ונכבה ונדליק את האירוע בזמן שאתם בודקים.

### מטלה 4: הפיסיקה בשלושת המשחקים

כל אחת מהתכונות שנלמדו מופיעה לפחות באחד מהמשחקים. **CharacterController** ממומש כאן, כי ל-`CharacterController` אין גרסה דו־ממדית ושלושת המשחקים שלנו דו־ממדיים.

| תכונה | איפה |
|---|---|
| **CharacterController** | **השוד המושלם:** המתגנב זז ב-`CharacterController.Move` מול `BoxCollider` תלת־ממדי על הקירות. אם הוא נתקע בקיר, התוכנית נכשלת ([`Character.cs`](Assets/Scripts/Actors/Character.cs), [`MapBuilder.cs`](Assets/Scripts/World/MapBuilder.cs)) |
| **Rigidbody2D** | השוד המושלם (דמויות Kinematic שזזות ב-`MovePosition` כדי שהטריגרים יזהו מגע), [כיבוש המפה](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest-Prototype), [רעש שמציל](https://github.com/Kfir-And-Evyatar-Game-Dev/Sound-of-Survival-prototype) |
| **AddForce** | [כיבוש המפה](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest-Prototype): שיגור פגזים והדיפה |
| **Raycast** | [כיבוש המפה](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest-Prototype): בחירת יחידה ואזור בעכבר |
| **Collision2D** | [כיבוש המפה](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest-Prototype), [רעש שמציל](https://github.com/Kfir-And-Evyatar-Game-Dev/Sound-of-Survival-prototype) |

### הריפוזיטוריז של המשחקים
| משחק | קוד | עיצוב |
|---|---|---|
| השוד המושלם | הריפו הזה | [Perfect-Heist-Design](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design) |
| כיבוש המפה | [Map-Conquest-Prototype](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest-Prototype) | [Map-Conquest](https://github.com/Kfir-And-Evyatar-Game-Dev/Map-Conquest) |
| רעש שמציל | [Sound-of-Survival-prototype](https://github.com/Kfir-And-Evyatar-Game-Dev/Sound-of-Survival-prototype) | [Sound-of-Survival](https://github.com/Kfir-And-Evyatar-Game-Dev/Sound-of-Survival) |

---

## על המשחק

"השוד המושלם" הוא משחק תכנון דו־ממדי במבט מלמעלה. בוחרים צוות שודדים, נותנים לכל דמות פקודות על **ציר זמן**, ורק כשהתוכנית מוכנה לוחצים **RUN** וצופים בדמויות מבצעות אותה לבד. **אין הגבלת זמן לתכנון.** אם השוד נכשל, מקבלים הסבר מה השתבש, והתוכנית נשמרת כדי לתקן אותה.

**רמת המדריך** מלמדת את המשחק צעד אחר צעד, ברמת פירוט שמתאימה גם למי שלא שיחק אף פעם: בכל צעד מסומן בהילה הדבר היחיד שאפשר ללחוץ עליו, עם הסבר קצר מה לעשות.

<img src="Assets/Resources/Portraits/Hacker.png" height="110"> <img src="Assets/Resources/Portraits/Sneak.png" height="110"> <img src="Assets/Resources/Portraits/Guard.png" height="110"> <img src="Assets/Resources/Portraits/Diamond.png" height="90">

## מהלך המשחק

1. **דף הבית:** בוחרים שוד. אפשר לבחור במדריך, בחנות התכשיטים, במוזיאון או בבנק.
2. **בחירת צוות:** חמש דמויות. לחיצה על דמות מציגה את היכולות שלה. במדריך בוחרים את **ההאקר** ואת **המתגנב**. שאר הדמויות מוצגות כצלליות נעולות.
3. **מפת התכנון:** רואים את השומר ואת מסלול הסיור שלו, את המצלמה ואת טווח הראייה שלה, את היהלום ואת רכב המילוט.
   - **לחיצה על דמות** פותחת את חלון ציר הזמן שלה, עם הפעולות שלה בלבד: הליכה, המתנה והרמה לכולם, ו־**כיבוי מצלמה** להאקר בלבד.
   - **ציר הזמן** מציג גם את השורות של שאר הדמויות, כדי לתאם תזמון.
4. **RUN:** הדמויות מבצעות את התוכנית. מי שמסיים את התוכנית ליד הרכב נכנס אליו, ואחרי שכולם בפנים עם היהלום הרכב נוסע ממסך המפה.
5. **סיום:**
   - **הצלחה:** עוברים למסך ניצחון, עם זמן ההרצה ומספר הניסיונות.
   - **כישלון:** חלון "Attempt failed" עם הסיבה, למשל "Sneak was seen by the guard at second 13.0", וחזרה לתכנון.

**שליטה:** לחיצה או הקשה בלבד, אותו קוד לעכבר ולמגע. המשחק מוצג לרוחב (Landscape).

---

## מטלה 3: ארבעת הנושאים, ואיפה הם בקוד

### 1. דגמים (Prefabs) ויצירה אוטומטית (Spawn), כולל דגמים מבינה מלאכותית
- **5 Prefabs** בתיקייה `Assets/Prefabs`: ‏Character, ‏Guard, ‏SecurityCamera, ‏Diamond ו־Exit (רכב המילוט).
- **[`LevelSpawner.cs`](Assets/Scripts/World/LevelSpawner.cs)** קורא את המפה, שכתובה כטקסט באותה צורה כמו במסמך התכנון, ויוצר עותק של ה־Prefab המתאים לכל תו עם `Instantiate`:

  | תו | נוצר |
  |---|---|
  | `&` | מצלמה |
  | `1` | שומר |
  | `$` | יהלום |
  | `X` | רכב מילוט |
  | `P` | הצוות שנבחר |

- **דגמים מ־AI:** את הדמויות, השומר, המצלמה, היהלום והרכב יצרנו ב־**Gemini**. הסרנו את הרקע וחתכנו כל אחד לקובץ PNG שקוף.
- גם המפה עצמה נבנית מקוד: [`MapBuilder.cs`](Assets/Scripts/World/MapBuilder.cs) מצייר רצפה וקירות דקים מאותה טבלת טקסט.

### 2. התנגשויות (דו־ממד)
- **דמויות:** ‏`Rigidbody2D` מסוג Kinematic ו־`CircleCollider2D`. הן זזות עם `MovePosition`, כדי שהפיזיקה תזהה מגע.
- **Triggers:**

  | אובייקט | מה קורה במגע | קוד |
  |---|---|---|
  | **מצלמה** | ‏`OnTriggerStay2D`: דמות בתוך הטווח, כשהמצלמה פעילה, מתגלה | [`SecurityCamera.cs`](Assets/Scripts/Actors/SecurityCamera.cs) |
  | **יהלום** | הדמות יודעת שהיא עומדת עליו ויכולה להרים אותו | [`Character.cs`](Assets/Scripts/Actors/Character.cs), [`Diamond.cs`](Assets/Scripts/World/Diamond.cs) |
  | **רכב המילוט** | דמות שסיימה את התוכנית בתוך הטריגר נכנסת לרכב תוך חצי שנייה, ואחר כך הרכב נוסע | [`ExitZone.cs`](Assets/Scripts/World/ExitZone.cs) |

- **השומר:** רואה 3 משבצות קדימה בזווית של 90°, ולא רואה דרך קירות ([`Guard.cs`](Assets/Scripts/Actors/Guard.cs)).

### 3. ניהול רמות ושמירת ערכי משתנים
- **××× ×× ×× ××©××§ ×¡×××:** ×× ×¨××× ×××¨×× ××××¨ ×××. [`HeistSession.cs`](Assets/Scripts/Game/HeistSession.cs) ××× × ××¡ (ScriptableObject) ×©×¢×××¨ ××× ××¡×¦× ××ª ××©×××¨ ××ª ××©×× ×©× ×××¨, ××ª ××¦×××ª, ××ª ××¡×¤×¨ ×× ××¡××× ××ª ×××ª ××× ×××¨×¦×. [`ScreenBootstrap.cs`](Assets/Scripts/UI/ScreenBootstrap.cs) ×××¢× ×××ª× ×¤×¢× ×××ª ×××¢×××¨ ×××ª× ×××¡××× ×××©××. [`SceneFlow.cs`](Assets/Scripts/Game/SceneFlow.cs) ×¨×§ ×¢×××¨ ××× ×¡×¦× ××ª, ×Ö¾[`PlayerProgress.cs`](Assets/Scripts/Game/PlayerProgress.cs) ×©×××¨ ××××©××¨ (`PlayerPrefs`) ××ª "××××¨×× ×××©××" ×××ª "××¤×ª××× × ×¦×¤×ª×".
- **ארבע סצנות:** ‏`MainMenu`, ‏`TeamSelect`, ‏`Tutorial` ו־`Win`.
- **מסך ניצחון** ([`WinScreen.cs`](Assets/Scripts/UI/WinScreen.cs)) מציג את הערכים שנשמרו ב־HeistSession.
- **חלון כישלון** מחזיר לתכנון, והתוכנית נשמרת.

### 4. התאמה לטלפונים ניידים
- **מסך לרוחב בלבד.**
- **אותו קוד לעכבר ולמגע:** אירועי UI, בלי מקשים.
- **כפתורים גדולים:** ממשק בקנה מידה של 1920×1080 שמתאים את עצמו לכל מסך.
- **[`CameraFit.cs`](Assets/Scripts/UI/CameraFit.cs)** מתאים את הזום של המצלמה כך שהמפה נכנסת לכל יחס מסך.
- **בנייה ל־WebGL** (itch.io, בדפדפן של הטלפון) **ול־Android** (APK).

---

## מבנה הקוד

| קובץ | תפקיד |
|---|---|
| `RunClock.cs` | שעון ההרצה **הדטרמיניסטי**: אותה תוכנית תמיד נותנת אותה תוצאה. מחליט על הצלחה או כישלון |
| `Commands.cs` | פקודות ציר הזמן: הליכה (מסלול BFS מסביב לקירות ולדלתות סגורות), המתנה, הרמה, כיבוי מצלמה, פריצת מנעול, מסוף, כיבוי לייזר, הסחת דעת ופתיחת כספת |
| `PlanLayout.cs` | מסדר את התוכניות של כל הצוות יחד, עד שזמני פתיחת הדלתות מפסיקים להשתנות |
| `HeistWorld.cs`, `Door.cs`, `Safe.cs` | מה שהפקודות פועלות עליו: דלתות, לייזרים, לוחות, מסופים, הכספת והשומרים |
| `DifficultySettings.cs` | הכללים של כל רמה (נכס ScriptableObject): מצלמות, אזעקה, זמני היכולות, קוד הכספת והרמזים |
| `SafeCodePanel.cs` | חלון הקוד של הכספת, עם הרמזים שהצוות אסף |
| `FloorPatterns.cs` | ציור הרצפות בקוד: שיש, פרקט וגרניט |
| `PlanningUI.cs` | מסך התכנון: לחיצה על דמות, חלון ציר הזמן, כפתורי הפעולות וחלון הכישלון |
| `TutorialDirector.cs` | שלבי המדריך במפה (כ־40 צעדים) |
| `GuideOverlay.cs`, `GuideRunner.cs` | מערכת ההדרכה: החשכה, הילה, חץ, בועת טקסט, וחסימת לחיצות מחוץ להילה |
| `MainMenuScreen.cs`, `TeamSelectScreen.cs`, `WinScreen.cs` | המסכים. הממשק נבנה בקוד, ונוצר אוטומטית עם `ScreenBootstrap.cs` |
| `UIKit.cs`, `CharacterCatalog.cs` | עזרים לבניית ממשק, ונתוני הדמויות |
| `OnlineHeistRoom.cs`, `HeistCoop.cs` ועוד | המשחק לשני שחקנים. הטבלה המלאה: [מטלה 9](#מטלה-9-משחק-שיתופי-לשני-שחקנים) |

---

## עזרה וכלי בינה מלאכותית

| כלי | למה השתמשנו בו |
|---|---|
| **Claude Code** (Anthropic) | כתיבת הקוד יחד איתנו, תכנון הארכיטקטורה (שעון הרצה דטרמיניסטי, פקודות, מערכת ההדרכה), ועיבוד התמונות: הסרת רקע מזויף וחיתוך לקבצים נפרדים |
| **Gemini** (Google) | יצירת התמונות של הדמויות, השומר, המצלמה, היהלום ורכב המילוט |

</div>

## מטלה 4 — הרצה וארכיטקטורה

פתחו את הפרויקט ב־Unity 6000.3.27f1, פתחו את הסצנה `Assets/Scenes/MainMenu.unity` ולחצו **Play**. בחרו במדריך והתקדמו עד לתכנון הצוות. אחרי שהמדריך מאפשר להריץ את התוכנית, אפשר לגרור על ציר הזמן לתצוגה מקדימה. לחצו **RUN** לביצוע. כישלון מחזיר לתכנון עם הפקודות שהוזנו, והצלחה מעבירה למסך הניצחון.

תיקיית `Actors` כוללת את הדמויות והאבטחה, `Game` את מצב המשחק וההרצה, `Planning` את פקודות ציר הזמן, `World` את המפה ואת העצמים בשלב, `UI` את המסכים והתצוגה המקדימה, ו־`Tutorial` את ההדרכה. התיקיות נמצאות תחת `Assets/Scripts`.

```mermaid
classDiagram
    LevelSpawner --> MapBuilder
    LevelSpawner --> Character
    LevelSpawner --> Guard
    LevelSpawner --> SecurityCamera
    LevelSpawner --> RunClock : מוסר את אובייקטי השלב
    Character --> Command : מכין ומבצע פקודות
    RunClock --> Character : מקדם את ההרצה
    RunClock --> Guard : בודק זיהוי
    SecurityCamera --> RunClock : מדווחת על זיהוי
    RunClock ..> PlanningUI : OnRunEnded
    PlanningUI --> PlanningMapPreview : מעדכן מסלולים וסימונים
    PlanningUI --> HeistSession : זמן וניסיונות
    TutorialDirector --> PlanningUI : מנחה פעולות
```

- בחרנו באירוע `OnRunEnded` במקום קריאה ישירה למסך מתוך `RunClock`. כך ההרצה מדווחת הצלחה או כישלון בלי להכיר את הממשק. `PlanningUI` מפסיק להאזין ב־`OnDisable` ונרשם מחדש כשהוא מופעל.
- שמרנו את הפקודות כטיפוסים נפרדים. החלופה הייתה מחלקה אחת עם תנאי לכל סוג פעולה. לכל פקודה יש חישוב משך וביצוע משלה, וציר הזמן משתמש בממשק המשותף של `Command`.
- הפרדנו את ציור המסלולים והסימונים ל־`PlanningMapPreview`. כך שינוי תצוגת הסיור או סימוני המפה מרוכז במחלקה שמציירת אותם.

מהירות הליכה, זמן כניסה לרכב, מידות בקר המתגנב ומרווח הסיום ניתנים לכוונון ב־Inspector. במהלך הרצה המתגנב משתמש ב־`CharacterController.Move` מול `BoxCollider` תלת־ממדי על קירות המדריך. איסוף היהלום והמילוט מזוהים באמצעות הטריגרים הדו־ממדיים.

`HeistSession` שומר צוות ותוצאות במעבר בין הסצנות, ו־`ScreenBootstrap` מעביר אותו לכל מסך ול־`LevelSpawner` כשהסצנה נטענת. אין במשחק עצמים סטטיים שמחזיקים מצב: `LevelSpawner` מעביר לכל מצלמה את ה־`RunClock` של השלב, ופקודת הכיבוי מחזיקה את המצלמה עצמה. הקטלוגים הסטטיים מחזיקים רק נתונים קבועים (הדמויות והשלבים). קוד המשחק נמצא באסמבלי `PerfectHeist.Game`, כדי שבדיקות PlayMode יוכלו להתייחס אליו בלי שהמשחק יכיר אותן.

כדי להוסיף שומר עם סיור שונה, עורכים את הגדרות הסיור ב־`LevelSpawner`. סוג אויב עם כללי זיהוי חדשים דורש סקריפט ו־Prefab משלו וחיבור למנגנון הדיווח של `RunClock`. כך מסך הכישלון יכול לקבל את אותה הודעה דרך האירוע הקיים. לחפץ חדש מוסיפים Prefab וסימון במפה, ומעדכנים את יצירתו ב־`LevelSpawner`. אם החפץ נדרש לניצחון, מעדכנים גם את כלל הניצחון ב־`RunClock`.

### בדיקת התאמה בין התרשים לקוד

המימוש מרחיב את התרשים הראשוני במחלקת `PlanningMapPreview`, שאליה הועבר ציור המסלולים והסימונים מתוך `PlanningUI`. התרשים שלמעלה מתעד את החיבור החדש ואת האירוע שהממשק מקבל בסיום הרצה.
