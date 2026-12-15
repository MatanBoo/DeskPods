using System.Collections.Generic;

// v0.12 widgets: the texts in all 9 languages (Hebrew is the key; en, ru, ar, es, fr, de, pt, zh). Keys that already exist keep their translation.
static class WidgetLang
{
    public static readonly string[] KeysForTest = {
        "שעונים בעולם",
        "GB",
        "קהילה · נבדק ואומת על ידי המפתח",
        "TB",
        "כולם",
        "השעה עכשיו בערים שאתה בוחר מכל העולם, בסדר שלך.",
        "לא נבחרו ערים. בחר ערים בהגדרות הווידג'ט.",
        "הזז למעלה",
        "הזז למטה",
        "הסר",
        "נוסף",
        "הוסף",
        "לא נמצאה עיר בשם הזה.",
        "הערים שלך",
        "מופיעות בווידג'ט לפי הסדר הזה (עד {0}).",
        "הוסף עיר",
        "חפש עיר בכל שפה.",
        "סל המיחזור כבר נמצא בתיקייה הזאת.",
        "תצוגת כרטיסים",
        "תצוגת רשימה",
        "צבע הפתק",
        "רגיל",
        "צהוב",
        "כתום",
        "ורוד",
        "סגול",
        "כחול",
        "ירוק",
        "אפור",
        "Esc או לחיצה מחוץ לפתק כדי לסיים. נשמר לבד.",
        "{0} ווידג'טים · {1} מוצגים",
        "{0} פתקים",
        "אין ווידג'טים שמתאימים לסינון הזה.",
        "אפשר להוסיף כמה פתקים שרוצים. כל פתק נגרר למקום משלו על שולחן העבודה.",
        "אפשר עד {0} פתקים.",
        "הווידג'טים שהוספת. אפשר להדליק ולכבות, לשנות הגדרות או להסיר.",
        "הווידג'טים שלי",
        "הוסף ווידג'טים",
        "הטקסט שבפתק יימחק.",
        "הצג ווידג'טים מהקהילה",
        "כוכבים ב-GitHub",
        "כל הווידג'טים",
        "למחוק את הפתק?",
        "מאומת ונבדק",
        "מאומתים",
        "מאיפה נטענת רשימת הווידג'טים של הקהילה. \"שחזר ברירת מחדל\" מחזיר את הקטלוג הרשמי של הקהילה.",
        "מומלץ על ידי המפתח",
        "מחק פתק",
        "מיין לפי",
        "נוצר על ידי המפתח",
        "נוצרו על ידי המפתח",
        "נשמר לבד תוך כדי כתיבה. אפשר גם ללחוץ פעמיים על פתק בשולחן העבודה ולכתוב בו ישירות.",
        "סדר אקראי",
        "עוד לא הוספת ווידג'טים",
        "עודכן {0}",
        "עודכן לאחרונה",
        "ערוך פתק",
        "פתח את החנות",
        "פתק {0}",
        "פתק חדש",
        "פתקים",
        "רשמיים",
        "שחזר ברירת מחדל",
        "הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods.",
        "גרסה {0}",
        "הסרטון ייפתח בנגן או בדפדפן",
        "חזרה לחנות",
        "מאת {0}",
        "עודכן לאחרונה: {0}",
        "פורסם: {0}",
        "פרטים",
        "צילומי מסך וסרטונים",
        "קהילה · לא נבדק על ידי המפתח",
        "רשמי ומאומת",
        "תיאור",
        "עוד לא הוספת ווידג'טים. אפשר להוסיף אותם מהחנות.",
        "נוסף · כבוי",
        "מומלצים על ידי המפתח",
        "עוד ווידג'טים רשמיים",
        "{0} ימים {1:00}:{2:00}:{3:00}",
        "אי אפשר לטעון את הקטלוג כרגע.",
        "אין עדיין ווידג'טים בקהילה.",
        "הווידג'טים בקהילה אינם רשמיים ולא נבדקו על ידי המפתח. ההורדה והשימוש בהם על אחריותך בלבד.",
        "הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים.",
        "החבילה לא תקינה ולא ניתן להוסיף אותה.",
        "הסר מהמחשב",
        "הקטלוג של הקהילה עוד לא באוויר.",
        "ווידג'ט מהקהילה",
        "ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח.",
        "ווידג'טים מהקהילה",
        "ווידג'טים שאנשים מהקהילה יצרו ושיתפו. הם לא רשמיים ולא נבדקים על ידי המפתח.",
        "חנות ווידג'טים",
        "טוען את הקטלוג…",
        "טען מחדש",
        "כדי לשמור עליך, ווידג'ט מהקהילה לא יכול להריץ קוד ולא יכול לגשת לקבצים או למחשב. הוא רק מציג טקסט ותמונות, ומתחבר לאינטרנט רק לכתובות שהוא מצהיר עליהן.",
        "כניסה לקהילה",
        "כתובת הקטלוג",
        "לא מתחבר לאינטרנט",
        "לא ניתן להוסיף את הווידג'ט",
        "לא רשמי ולא נבדק על ידי המפתח. לא מריץ קוד ולא ניגש לקבצים או למחשב.",
        "מאיפה נטענת רשימת הווידג'טים של הקהילה.",
        "מאת {0} · גרסה {1}",
        "מוחק את הווידג'ט מהמחשב.",
        "מתחבר אל: ",
        "קהילה",
        "רשמי",
        "רשמיים ומאומתים",
        "רשמיים וקהילה",
        "{0} השמעות",
        "{0} שע' {1} דק'",
        "אמנים מובילים",
        "שירים מובילים",
        "ההיסטוריה מתחילה מהרגע שהפעלת את הווידג'ט הזה או את ווידג'ט המוזיקה, ונשמרת רק כשאחד מהם פועל. שיר נספר אחרי 30 שניות האזנה.",
        "ההיסטוריה נשמרת רק במחשב הזה (בתיקייה של DeskPods) ולא נשלחת לשום מקום.",
        "הכל",
        "חודש",
        "שבוע",
        "כמה המעבד, כרטיס המסך, הזיכרון והדיסקים בשימוש עכשיו, עם טמפרטורות.",
        "מוחק את כל היסטוריית ההאזנה מהמחשב.",
        "מתי זה נשמר",
        "נקה היסטוריה",
        "סיכום פרטי של מה ששמעת במחשב הזה: השירים והאמנים המובילים וכמה זמן האזנת.",
        "עוד אין היסטוריה. ההיסטוריה נשמרת רק מהרגע שהווידג'ט הופעל, ושיר נספר אחרי 30 שניות האזנה.",
        "פרטיות",
        "סיכום האזנה",
        "כרטיס מסך",
        "לא נבחרו מדדים. בחר מה להציג בהגדרות הווידג'ט.",
        "דיסקים",
        "טמפרטורות",
        "כמה מהמעבד בשימוש.",
        "שימוש בכרטיס המסך וזיכרון הכרטיס.",
        "כמה זיכרון RAM בשימוש.",
        "מקום פנוי בכל דיסק.",
        "מעלות קטנות ליד המדד, כשאפשר לקרוא אותן.",
        "טמפרטורת כרטיס המסך: זמינה.",
        "טמפרטורת כרטיס המסך: לא זמינה במחשב הזה.",
        "טמפרטורת המעבד והזיכרון: Windows לא מאפשר לקרוא אותן בלי הרשאות מנהל או התקנת מנהל התקן, ולכן הן לא מוצגות.",
        "רק השבוע",
        "גרסה קטנה של לוח השנה שמציגה רק את השבוע הנוכחי.",
        "{0} מוצמדות",
        "{0} סמלים ברשימה (אין הגבלה): ",
        "איך זה עובד",
        "אין חיבור לנתוני מזג האוויר",
        "אין חיבור לנתונים כרגע",
        "אין נתונים לטווח הזה",
        "אפשר לגרור את הווידג'ט לכל מקום בשולחן העבודה, או לבחור פינה:",
        "אפשרויות",
        "באיחור של כ-{0} דק'",
        "בהיר ברובו",
        "בהיר",
        "בחר מניה ולחץ \"הוסף להשוואה\" כדי להשוות כמה על אותו גרף",
        "בטל הצמדה",
        "בטל נעילת מיקום",
        "במרכז",
        "גודל",
        "גשם",
        "דיגיטלי",
        "הגדרות הווידג'ט",
        "הווידג'ט מציג את מה שמתנגן בכל אפליקציה שמופיעה בפקדי המדיה של Windows. הסרגל משנה את עוצמת השמע של Windows, וגלגלת העכבר עליו משנה אותה בעדינות.",
        "הוסף להשוואה",
        "הוסף לרשימה",
        "המיקום עכשיו: ",
        "המיקום שלי",
        "הסר מההשוואה",
        "הסר מהרשימה",
        "הסתר ווידג'ט",
        "הפעל מוזיקה בכל נגן",
        "הצג על שולחן העבודה",
        "הצג שניות",
        "הצמד לשולחן העבודה",
        "הרשימה ריקה. חפש למעלה כדי להוסיף",
        "הרשימה ריקה. לחץ + כדי להוסיף",
        "השוואה:",
        "השוק סגור",
        "ווידג'טים",
        "זכוכית",
        "חי",
        "חפש והוסף",
        "חפש מניה, קרן סל, מטבע או קריפטו…",
        "חפש",
        "טבעת",
        "טוען…",
        "טיפ: לחיצה ימנית על ווידג'ט בשולחן העבודה פותחת תפריט עם הגדרות, נעילה והסתרה.",
        "טפטוף",
        "יותר מדי בקשות, מנסה שוב בעוד דקה",
        "יחידות",
        "כבוי",
        "כהה",
        "כיוון",
        "כמה הרקע של הווידג'ט אטום",
        "כמה מהרשימה מוצגים על שולחן העבודה",
        "כשהווידג'ט כבוי הוא לא רץ בכלל ולא משתמש באינטרנט",
        "לא נמצאו תוצאות",
        "לא נתמך בגרסת Windows הזו",
        "לא עודכן לאחרונה",
        "לאורך",
        "לחות",
        "למטה מימין",
        "למטה משמאל",
        "למעלה מימין",
        "למעלה משמאל",
        "לפי כתובת האינטרנט (משוער)",
        "לפי כתובת האינטרנט בלבד. בלי בקשת מיקום מ-Windows.",
        "לרוחב",
        "מה שמתנגן עכשיו בכל נגן שמופיע בפקדי המדיה של Windows (Spotify, YouTube בדפדפן ועוד), עם כפתורי שליטה ועוצמת שמע.",
        "מוזיקה",
        "מונע הזזה בטעות",
        "מוצג על שולחן העבודה",
        "מוצמד לשולחן העבודה",
        "מושהה לרגע",
        "מזג אוויר",
        "מזג האוויר עכשיו ותחזית לימים הקרובים.",
        "מחוגים",
        "מחירים חיים של מניות, קרנות סל, מטבעות וקריפטו, עם גרפים, השוואה והצמדה לשולחן העבודה.",
        "מחפש…",
        "מינימלי",
        "מיקום אוטומטי",
        "מיקום על המסך",
        "מיקום",
        "ממטרי שלג",
        "ממטרים",
        "מניות וקריפטו",
        "מסך שני, למטה",
        "מסך שני, למעלה",
        "מעונן חלקית",
        "מעונן",
        "מרגיש כמו",
        "נבחר: ",
        "נעל מיקום",
        "נתונים: Yahoo Finance. בחלק מהבורסות המחירים באיחור של 15-20 דקות. לא ייעוץ השקעות.",
        "סופת רעמים",
        "עיצוב השעון",
        "עיצוב",
        "עיר",
        "ערפל",
        "פתח גרף",
        "פתח מניות וקריפטו",
        "צבע הדגשה",
        "קמ\"ש",
        "רוח",
        "רשימת המעקב",
        "שום דבר לא מתנגן",
        "שורות בווידג'ט",
        "שלג",
        "שעון 24 שעות",
        "שעון על שולחן העבודה בכמה עיצובים.",
        "שעון",
        "שקוף",
        "שקיפות הרקע",
        "תצוגה",
        "עיר וארץ",
        "כל עיר בעולם. אפשר להוסיף פסיק וארץ, למשל: פריז, צרפת",
        "מעבד",
        "זיכרון",
        "דיסק",
        "{0} פנויים",
        "פתק ריק. לחיצה כפולה כדי לכתוב בו.",
        "פתק",
        "הפסקה",
        "עבודה",
        "טיימר",
        "מוכן",
        "מושהה",
        "ביצועי המחשב",
        "טיימר ופומודורו",
        "לוח שנה",
        "כמה המעבד, הזיכרון והדיסקים בשימוש עכשיו.",
        "פתק קטן על שולחן העבודה. כותבים בו כאן, או בלחיצה כפולה עליו.",
        "טיימר עם התחל, השהה ואיפוס, או פומודורו: עבודה והפסקה לסירוגין.",
        "לוח שנה חודשי עם התאריך העברי.",
        "המספרים מתעדכנים כל 2 שניות. הווידג'ט רק קורא נתונים מ-Windows ולא משנה כלום.",
        "מה כתוב בפתק",
        "נשמר לבד תוך כדי כתיבה.",
        "זמן עבודה",
        "אורך הטיימר",
        "{0} דק'",
        "פומודורו",
        "עבודה והפסקה לסירוגין, עם צליל בסוף כל שלב.",
        "זמן הפסקה",
        "תאריך עברי",
        "מציג גם את התאריך העברי של היום ושל כל יום בחודש.",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey("{0} מוצמדות")) tr["{0} מוצמדות"] = new[] { "{0} pinned", "закреплено: {0}", "{0} مثبتة", "{0} fijados", "{0} épinglés", "{0} angeheftet", "{0} fixados", "已固定 {0} 个" };
        if (!tr.ContainsKey("{0} סמלים ברשימה (אין הגבלה): ")) tr["{0} סמלים ברשימה (אין הגבלה): "] = new[] { "{0} symbols in the list (no limit): ", "Символов в списке: {0} (без ограничений): ", "{0} رموز في القائمة (بلا حد): ", "{0} símbolos en la lista (sin límite): ", "{0} symboles dans la liste (sans limite) : ", "{0} Symbole in der Liste (unbegrenzt): ", "{0} símbolos na lista (sem limite): ", "列表中有 {0} 个代码（不限数量）：" };
        if (!tr.ContainsKey("איך זה עובד")) tr["איך זה עובד"] = new[] { "How it works", "Как это работает", "كيف يعمل", "Cómo funciona", "Comment ça marche", "So funktioniert es", "Como funciona", "工作原理" };
        if (!tr.ContainsKey("אין חיבור לנתוני מזג האוויר")) tr["אין חיבור לנתוני מזג האוויר"] = new[] { "Can't reach weather data", "Нет связи с данными о погоде", "تعذر الوصول إلى بيانات الطقس", "No se pueden obtener los datos del tiempo", "Impossible d'obtenir la météo", "Wetterdaten nicht erreichbar", "Sem acesso aos dados do tempo", "无法获取天气数据" };
        if (!tr.ContainsKey("אין חיבור לנתונים כרגע")) tr["אין חיבור לנתונים כרגע"] = new[] { "Can't reach the data right now", "Сейчас нет связи с данными", "تعذر الوصول إلى البيانات الآن", "No se pueden obtener los datos ahora", "Données inaccessibles pour le moment", "Daten gerade nicht erreichbar", "Sem acesso aos dados agora", "暂时无法获取数据" };
        if (!tr.ContainsKey("אין נתונים לטווח הזה")) tr["אין נתונים לטווח הזה"] = new[] { "No data for this range", "Нет данных за этот период", "لا توجد بيانات لهذه الفترة", "No hay datos para este periodo", "Pas de données pour cette période", "Keine Daten für diesen Zeitraum", "Sem dados para este período", "此时间范围无数据" };
        if (!tr.ContainsKey("אפשר לגרור את הווידג'ט לכל מקום בשולחן העבודה, או לבחור פינה:")) tr["אפשר לגרור את הווידג'ט לכל מקום בשולחן העבודה, או לבחור פינה:"] = new[] { "Drag the widget anywhere on the desktop, or pick a spot:", "Перетащите виджет в любое место рабочего стола или выберите угол:", "اسحب الأداة إلى أي مكان على سطح المكتب، أو اختر موضعًا:", "Arrastra el widget a cualquier lugar del escritorio o elige una posición:", "Faites glisser le widget n'importe où sur le bureau, ou choisissez un emplacement :", "Zieh das Widget an eine beliebige Stelle auf dem Desktop oder wähle eine Position:", "Arraste o widget para qualquer lugar da área de trabalho ou escolha uma posição:", "可将小组件拖到桌面任意位置，或选择一个位置：" };
        if (!tr.ContainsKey("אפשרויות")) tr["אפשרויות"] = new[] { "Options", "Параметры", "خيارات", "Opciones", "Options", "Optionen", "Opções", "选项" };
        if (!tr.ContainsKey("באיחור של כ-{0} דק'")) tr["באיחור של כ-{0} דק'"] = new[] { "Delayed ~{0} min", "Задержка ~{0} мин", "متأخر ~{0} د", "Retraso ~{0} min", "Différé ~{0} min", "Verzögert ~{0} Min.", "Atraso ~{0} min", "延迟约 {0} 分钟" };
        if (!tr.ContainsKey("בהיר ברובו")) tr["בהיר ברובו"] = new[] { "Mostly clear", "Преимущественно ясно", "صافٍ في الغالب", "Mayormente despejado", "Plutôt dégagé", "Überwiegend klar", "Predominantemente limpo", "大致晴朗" };
        if (!tr.ContainsKey("בהיר")) tr["בהיר"] = new[] { "Light", "Светлый", "فاتح", "Claro", "Clair", "Hell", "Claro", "浅色" };
        if (!tr.ContainsKey("בחר מניה ולחץ \"הוסף להשוואה\" כדי להשוות כמה על אותו גרף")) tr["בחר מניה ולחץ \"הוסף להשוואה\" כדי להשוות כמה על אותו גרף"] = new[] { "Pick a symbol and click \"Add to compare\" to compare several on one chart", "Выберите символ и нажмите «Добавить к сравнению», чтобы сравнить несколько на одном графике", "اختر رمزًا وانقر \"إضافة للمقارنة\" لمقارنة عدة رموز على رسم واحد", "Elige un símbolo y pulsa \"Añadir a la comparación\" para comparar varios en un gráfico", "Choisissez un symbole et cliquez sur « Ajouter à la comparaison » pour en comparer plusieurs sur un graphique", "Wähle ein Symbol und klicke auf „Zum Vergleich hinzufügen“, um mehrere in einem Diagramm zu vergleichen", "Escolha um símbolo e clique em \"Adicionar à comparação\" para comparar vários no mesmo gráfico", "选择一个代码并点击“加入比较”，即可在同一图表中比较多个" };
        if (!tr.ContainsKey("בטל הצמדה")) tr["בטל הצמדה"] = new[] { "Unpin", "Открепить", "إلغاء التثبيت", "Desfijar", "Détacher", "Lösen", "Desafixar", "取消固定" };
        if (!tr.ContainsKey("בטל נעילת מיקום")) tr["בטל נעילת מיקום"] = new[] { "Unlock position", "Разблокировать положение", "إلغاء قفل الموضع", "Desbloquear posición", "Déverrouiller la position", "Position entsperren", "Desbloquear posição", "解锁位置" };
        if (!tr.ContainsKey("במרכז")) tr["במרכז"] = new[] { "Center", "По центру", "في الوسط", "Centro", "Centre", "Mitte", "Centro", "居中" };
        if (!tr.ContainsKey("גודל")) tr["גודל"] = new[] { "Size", "Размер", "الحجم", "Tamaño", "Taille", "Größe", "Tamanho", "大小" };
        if (!tr.ContainsKey("גשם")) tr["גשם"] = new[] { "Rain", "Дождь", "مطر", "Lluvia", "Pluie", "Regen", "Chuva", "雨" };
        if (!tr.ContainsKey("דיגיטלי")) tr["דיגיטלי"] = new[] { "Digital", "Цифровые", "رقمية", "Digital", "Numérique", "Digital", "Digital", "数字" };
        if (!tr.ContainsKey("הגדרות הווידג'ט")) tr["הגדרות הווידג'ט"] = new[] { "Widget settings", "Настройки виджета", "إعدادات الأداة", "Ajustes del widget", "Paramètres du widget", "Widget-Einstellungen", "Configurações do widget", "小组件设置" };
        if (!tr.ContainsKey("הווידג'ט מציג את מה שמתנגן בכל אפליקציה שמופיעה בפקדי המדיה של Windows. הסרגל משנה את עוצמת השמע של Windows, וגלגלת העכבר עליו משנה אותה בעדינות.")) tr["הווידג'ט מציג את מה שמתנגן בכל אפליקציה שמופיעה בפקדי המדיה של Windows. הסרגל משנה את עוצמת השמע של Windows, וגלגלת העכבר עליו משנה אותה בעדינות."] = new[] { "The widget shows what's playing in any app that appears in the Windows media controls. The slider changes the Windows volume, and the mouse wheel over it adjusts it gently.", "Виджет показывает, что играет в любом приложении из медиаэлементов Windows. Ползунок меняет громкость Windows, а колесо мыши над ним — плавно.", "تعرض الأداة ما يُشغَّل في أي تطبيق يظهر في عناصر تحكم الوسائط في Windows. يغيّر الشريط مستوى صوت Windows، وتعدّله عجلة الماوس فوقه بلطف.", "El widget muestra lo que suena en cualquier app que aparezca en los controles multimedia de Windows. El control cambia el volumen de Windows y la rueda del ratón lo ajusta suavemente.", "Le widget affiche ce qui joue dans toute appli présente dans les contrôles multimédias de Windows. Le curseur change le volume de Windows, et la molette de la souris l'ajuste en douceur.", "Das Widget zeigt, was in einer App läuft, die in den Windows-Mediensteuerelementen erscheint. Der Regler ändert die Windows-Lautstärke, das Mausrad darüber fein.", "O widget mostra o que está tocando em qualquer app que aparece nos controles de mídia do Windows. O controle muda o volume do Windows e a roda do mouse o ajusta suavemente.", "小组件显示 Windows 媒体控件中任意应用正在播放的内容。滑块调节 Windows 音量，在其上滚动鼠标滚轮可微调。" };
        if (!tr.ContainsKey("הוסף להשוואה")) tr["הוסף להשוואה"] = new[] { "Add to compare", "Добавить к сравнению", "إضافة للمقارنة", "Añadir a la comparación", "Ajouter à la comparaison", "Zum Vergleich hinzufügen", "Adicionar à comparação", "加入比较" };
        if (!tr.ContainsKey("הוסף לרשימה")) tr["הוסף לרשימה"] = new[] { "Add to watchlist", "В список отслеживания", "إضافة إلى قائمة المتابعة", "Añadir a la lista", "Ajouter à la liste", "Zur Watchlist hinzufügen", "Adicionar à lista", "加入关注列表" };
        if (!tr.ContainsKey("המיקום עכשיו: ")) tr["המיקום עכשיו: "] = new[] { "Current location: ", "Текущее место: ", "الموقع الحالي: ", "Ubicación actual: ", "Lieu actuel : ", "Aktueller Ort: ", "Local atual: ", "当前位置：" };
        if (!tr.ContainsKey("המיקום שלי")) tr["המיקום שלי"] = new[] { "My location", "Моё местоположение", "موقعي", "Mi ubicación", "Ma position", "Mein Standort", "Minha localização", "我的位置" };
        if (!tr.ContainsKey("הסר מההשוואה")) tr["הסר מההשוואה"] = new[] { "Remove from compare", "Убрать из сравнения", "إزالة من المقارنة", "Quitar de la comparación", "Retirer de la comparaison", "Aus Vergleich entfernen", "Remover da comparação", "移出比较" };
        if (!tr.ContainsKey("הסר מהרשימה")) tr["הסר מהרשימה"] = new[] { "Remove from watchlist", "Убрать из списка", "إزالة من القائمة", "Quitar de la lista", "Retirer de la liste", "Aus Watchlist entfernen", "Remover da lista", "移出关注列表" };
        if (!tr.ContainsKey("הסתר ווידג'ט")) tr["הסתר ווידג'ט"] = new[] { "Hide widget", "Скрыть виджет", "إخفاء الأداة", "Ocultar widget", "Masquer le widget", "Widget ausblenden", "Ocultar widget", "隐藏小组件" };
        if (!tr.ContainsKey("הפעל מוזיקה בכל נגן")) tr["הפעל מוזיקה בכל נגן"] = new[] { "Play music in any player", "Включите музыку в любом плеере", "شغّل الموسيقى في أي مشغل", "Reproduce música en cualquier reproductor", "Lancez de la musique dans n'importe quel lecteur", "Spiel Musik in einem beliebigen Player ab", "Toque música em qualquer player", "在任意播放器中播放音乐" };
        if (!tr.ContainsKey("הצג על שולחן העבודה")) tr["הצג על שולחן העבודה"] = new[] { "Show on desktop", "Показывать на рабочем столе", "إظهار على سطح المكتب", "Mostrar en el escritorio", "Afficher sur le bureau", "Auf dem Desktop anzeigen", "Mostrar na área de trabalho", "在桌面上显示" };
        if (!tr.ContainsKey("הצג שניות")) tr["הצג שניות"] = new[] { "Show seconds", "Показывать секунды", "إظهار الثواني", "Mostrar segundos", "Afficher les secondes", "Sekunden anzeigen", "Mostrar segundos", "显示秒" };
        if (!tr.ContainsKey("הצמד לשולחן העבודה")) tr["הצמד לשולחן העבודה"] = new[] { "Pin to desktop", "Закрепить на рабочем столе", "تثبيت على سطح المكتب", "Fijar en el escritorio", "Épingler sur le bureau", "An Desktop anheften", "Fixar na área de trabalho", "固定到桌面" };
        if (!tr.ContainsKey("הרשימה ריקה. חפש למעלה כדי להוסיף")) tr["הרשימה ריקה. חפש למעלה כדי להוסיף"] = new[] { "The list is empty. Search above to add", "Список пуст. Найдите выше, чтобы добавить", "القائمة فارغة. ابحث في الأعلى للإضافة", "La lista está vacía. Busca arriba para añadir", "La liste est vide. Cherchez ci-dessus pour ajouter", "Die Liste ist leer. Oben suchen zum Hinzufügen", "A lista está vazia. Pesquise acima para adicionar", "列表为空。在上方搜索以添加" };
        if (!tr.ContainsKey("הרשימה ריקה. לחץ + כדי להוסיף")) tr["הרשימה ריקה. לחץ + כדי להוסיף"] = new[] { "The list is empty. Click + to add", "Список пуст. Нажмите +, чтобы добавить", "القائمة فارغة. انقر + للإضافة", "La lista está vacía. Pulsa + para añadir", "La liste est vide. Cliquez sur + pour ajouter", "Die Liste ist leer. Klicke auf + zum Hinzufügen", "A lista está vazia. Clique em + para adicionar", "列表为空。点击 + 添加" };
        if (!tr.ContainsKey("השוואה:")) tr["השוואה:"] = new[] { "Compare:", "Сравнение:", "مقارنة:", "Comparar:", "Comparer :", "Vergleich:", "Comparar:", "比较：" };
        if (!tr.ContainsKey("השוק סגור")) tr["השוק סגור"] = new[] { "Market closed", "Рынок закрыт", "السوق مغلق", "Mercado cerrado", "Marché fermé", "Markt geschlossen", "Mercado fechado", "已休市" };
        if (!tr.ContainsKey("ווידג'טים")) tr["ווידג'טים"] = new[] { "Widgets", "Виджеты", "الأدوات", "Widgets", "Widgets", "Widgets", "Widgets", "小组件" };
        if (!tr.ContainsKey("זכוכית")) tr["זכוכית"] = new[] { "Frosted glass", "Матовое стекло", "زجاج مصنفر", "Vidrio esmerilado", "Verre dépoli", "Milchglas", "Vidro fosco", "磨砂玻璃" };
        if (!tr.ContainsKey("חי")) tr["חי"] = new[] { "Live", "В реальном времени", "مباشر", "En vivo", "En direct", "Live", "Ao vivo", "实时" };
        if (!tr.ContainsKey("חפש והוסף")) tr["חפש והוסף"] = new[] { "Search & add", "Найти и добавить", "بحث وإضافة", "Buscar y añadir", "Rechercher et ajouter", "Suchen & hinzufügen", "Pesquisar e adicionar", "搜索并添加" };
        if (!tr.ContainsKey("חפש מניה, קרן סל, מטבע או קריפטו…")) tr["חפש מניה, קרן סל, מטבע או קריפטו…"] = new[] { "Search a stock, ETF, currency or crypto…", "Акция, ETF, валюта или криптовалюта…", "ابحث عن سهم أو صندوق أو عملة أو عملة مشفرة…", "Busca una acción, ETF, divisa o cripto…", "Rechercher une action, un ETF, une devise ou une crypto…", "Aktie, ETF, Währung oder Krypto suchen…", "Pesquise ação, ETF, moeda ou cripto…", "搜索股票、ETF、货币或加密货币…" };
        if (!tr.ContainsKey("חפש")) tr["חפש"] = new[] { "Search", "Найти", "بحث", "Buscar", "Rechercher", "Suchen", "Pesquisar", "搜索" };
        if (!tr.ContainsKey("טבעת")) tr["טבעת"] = new[] { "Ring", "Кольцо", "حلقة", "Anillo", "Anneau", "Ring", "Anel", "圆环" };
        if (!tr.ContainsKey("טוען…")) tr["טוען…"] = new[] { "Loading…", "Загрузка…", "جارٍ التحميل…", "Cargando…", "Chargement…", "Wird geladen…", "Carregando…", "正在加载…" };
        if (!tr.ContainsKey("טיפ: לחיצה ימנית על ווידג'ט בשולחן העבודה פותחת תפריט עם הגדרות, נעילה והסתרה.")) tr["טיפ: לחיצה ימנית על ווידג'ט בשולחן העבודה פותחת תפריט עם הגדרות, נעילה והסתרה."] = new[] { "Tip: right-click a widget on the desktop for settings, lock and hide.", "Совет: щёлкните виджет правой кнопкой для настроек, блокировки и скрытия.", "نصيحة: انقر بزر الماوس الأيمن على أداة في سطح المكتب للإعدادات والقفل والإخفاء.", "Consejo: haz clic derecho en un widget del escritorio para ajustes, bloquear y ocultar.", "Astuce : clic droit sur un widget du bureau pour les paramètres, le verrouillage et le masquage.", "Tipp: Rechtsklick auf ein Widget auf dem Desktop für Einstellungen, Sperren und Ausblenden.", "Dica: clique com o botão direito em um widget da área de trabalho para configurações, bloqueio e ocultar.", "提示：右键单击桌面上的小组件可打开设置、锁定和隐藏。" };
        if (!tr.ContainsKey("טפטוף")) tr["טפטוף"] = new[] { "Drizzle", "Морось", "رذاذ", "Llovizna", "Bruine", "Nieselregen", "Garoa", "毛毛雨" };
        if (!tr.ContainsKey("יותר מדי בקשות, מנסה שוב בעוד דקה")) tr["יותר מדי בקשות, מנסה שוב בעוד דקה"] = new[] { "Too many requests, retrying in a minute", "Слишком много запросов, повтор через минуту", "طلبات كثيرة جدًا، إعادة المحاولة بعد دقيقة", "Demasiadas solicitudes, reintentando en un minuto", "Trop de requêtes, nouvel essai dans une minute", "Zu viele Anfragen, neuer Versuch in einer Minute", "Muitas solicitações, tentando de novo em um minuto", "请求过多，一分钟后重试" };
        if (!tr.ContainsKey("יחידות")) tr["יחידות"] = new[] { "Units", "Единицы", "الوحدات", "Unidades", "Unités", "Einheiten", "Unidades", "单位" };
        if (!tr.ContainsKey("כבוי")) tr["כבוי"] = new[] { "Off", "Выключен", "متوقفة", "Desactivado", "Désactivé", "Aus", "Desligado", "已关闭" };
        if (!tr.ContainsKey("כהה")) tr["כהה"] = new[] { "Dark", "Тёмный", "داكن", "Oscuro", "Sombre", "Dunkel", "Escuro", "深色" };
        if (!tr.ContainsKey("כיוון")) tr["כיוון"] = new[] { "Orientation", "Ориентация", "الاتجاه", "Orientación", "Orientation", "Ausrichtung", "Orientação", "方向" };
        if (!tr.ContainsKey("כמה הרקע של הווידג'ט אטום")) tr["כמה הרקע של הווידג'ט אטום"] = new[] { "How solid the widget background is", "Насколько непрозрачен фон виджета", "مدى عتامة خلفية الأداة", "Qué tan opaco es el fondo del widget", "Opacité du fond du widget", "Wie deckend der Widget-Hintergrund ist", "Quão opaco é o fundo do widget", "小组件背景的不透明程度" };
        if (!tr.ContainsKey("כמה מהרשימה מוצגים על שולחן העבודה")) tr["כמה מהרשימה מוצגים על שולחן העבודה"] = new[] { "How many from the list show on the desktop", "Сколько из списка показывать на рабочем столе", "عدد العناصر المعروضة من القائمة على سطح المكتب", "Cuántos de la lista se muestran en el escritorio", "Combien de la liste s'affichent sur le bureau", "Wie viele aus der Liste auf dem Desktop erscheinen", "Quantos da lista aparecem na área de trabalho", "在桌面上显示列表中的几项" };
        if (!tr.ContainsKey("כשהווידג'ט כבוי הוא לא רץ בכלל ולא משתמש באינטרנט")) tr["כשהווידג'ט כבוי הוא לא רץ בכלל ולא משתמש באינטרנט"] = new[] { "When off, the widget doesn't run at all and uses no internet", "Выключенный виджет не работает и не использует интернет", "عند الإيقاف لا تعمل الأداة إطلاقًا ولا تستخدم الإنترنت", "Desactivado, el widget no se ejecuta y no usa internet", "Désactivé, le widget ne tourne pas et n'utilise pas Internet", "Ausgeschaltet läuft das Widget gar nicht und nutzt kein Internet", "Desligado, o widget não roda e não usa a internet", "关闭时小组件完全不运行，也不使用网络" };
        if (!tr.ContainsKey("לא נמצאו תוצאות")) tr["לא נמצאו תוצאות"] = new[] { "No results", "Ничего не найдено", "لا نتائج", "Sin resultados", "Aucun résultat", "Keine Ergebnisse", "Nenhum resultado", "无结果" };
        if (!tr.ContainsKey("לא נתמך בגרסת Windows הזו")) tr["לא נתמך בגרסת Windows הזו"] = new[] { "Not supported on this Windows version", "Не поддерживается в этой версии Windows", "غير مدعوم في إصدار Windows هذا", "No compatible con esta versión de Windows", "Non pris en charge par cette version de Windows", "In dieser Windows-Version nicht unterstützt", "Não suportado nesta versão do Windows", "此 Windows 版本不支持" };
        if (!tr.ContainsKey("לא עודכן לאחרונה")) tr["לא עודכן לאחרונה"] = new[] { "Not updated recently", "Давно не обновлялось", "لم يُحدَّث مؤخرًا", "Sin actualizar recientemente", "Pas mis à jour récemment", "Länger nicht aktualisiert", "Sem atualização recente", "最近未更新" };
        if (!tr.ContainsKey("לאורך")) tr["לאורך"] = new[] { "Vertical", "Вертикально", "عمودي", "Vertical", "Vertical", "Hochformat", "Vertical", "纵向" };
        if (!tr.ContainsKey("לחות")) tr["לחות"] = new[] { "Humidity", "Влажность", "الرطوبة", "Humedad", "Humidité", "Luftfeuchte", "Umidade", "湿度" };
        if (!tr.ContainsKey("למטה מימין")) tr["למטה מימין"] = new[] { "Bottom right", "Справа внизу", "أسفل اليمين", "Abajo a la derecha", "En bas à droite", "Unten rechts", "Inferior direito", "右下" };
        if (!tr.ContainsKey("למטה משמאל")) tr["למטה משמאל"] = new[] { "Bottom left", "Слева внизу", "أسفل اليسار", "Abajo a la izquierda", "En bas à gauche", "Unten links", "Inferior esquerdo", "左下" };
        if (!tr.ContainsKey("למעלה מימין")) tr["למעלה מימין"] = new[] { "Top right", "Справа вверху", "أعلى اليمين", "Arriba a la derecha", "En haut à droite", "Oben rechts", "Superior direito", "右上" };
        if (!tr.ContainsKey("למעלה משמאל")) tr["למעלה משמאל"] = new[] { "Top left", "Слева вверху", "أعلى اليسار", "Arriba a la izquierda", "En haut à gauche", "Oben links", "Superior esquerdo", "左上" };
        if (!tr.ContainsKey("לפי כתובת האינטרנט (משוער)")) tr["לפי כתובת האינטרנט (משוער)"] = new[] { "From your internet address (approximate)", "По интернет-адресу (приблизительно)", "حسب عنوان الإنترنت (تقريبي)", "Según tu dirección de internet (aproximada)", "D'après votre adresse Internet (approximatif)", "Anhand der Internetadresse (ungefähr)", "Pelo endereço de internet (aproximado)", "根据网络地址（大致）" };
        if (!tr.ContainsKey("לפי כתובת האינטרנט בלבד. בלי בקשת מיקום מ-Windows.")) tr["לפי כתובת האינטרנט בלבד. בלי בקשת מיקום מ-Windows."] = new[] { "From your internet address only. No Windows location prompt.", "Только по интернет-адресу. Без запроса местоположения Windows.", "حسب عنوان الإنترنت فقط. دون طلب موقع من Windows.", "Solo por tu dirección de internet. Sin solicitud de ubicación de Windows.", "Uniquement d'après l'adresse Internet. Aucune demande de localisation Windows.", "Nur anhand der Internetadresse. Keine Standortabfrage von Windows.", "Apenas pelo endereço de internet. Sem pedido de localização do Windows.", "仅根据网络地址，不会弹出 Windows 位置请求。" };
        if (!tr.ContainsKey("לרוחב")) tr["לרוחב"] = new[] { "Horizontal", "Горизонтально", "أفقي", "Horizontal", "Horizontal", "Querformat", "Horizontal", "横向" };
        if (!tr.ContainsKey("מה שמתנגן עכשיו בכל נגן שמופיע בפקדי המדיה של Windows (Spotify, YouTube בדפדפן ועוד), עם כפתורי שליטה ועוצמת שמע.")) tr["מה שמתנגן עכשיו בכל נגן שמופיע בפקדי המדיה של Windows (Spotify, YouTube בדפדפן ועוד), עם כפתורי שליטה ועוצמת שמע."] = new[] { "What's playing now in any player shown in the Windows media controls (Spotify, YouTube in a browser and more), with playback buttons and volume.", "Что играет сейчас в любом плеере из медиаэлементов Windows (Spotify, YouTube в браузере и др.), с кнопками управления и громкостью.", "ما يُشغَّل الآن في أي مشغل يظهر في عناصر تحكم الوسائط في Windows (Spotify وYouTube في المتصفح وغيرها)، مع أزرار التحكم ومستوى الصوت.", "Lo que suena ahora en cualquier reproductor de los controles multimedia de Windows (Spotify, YouTube en el navegador y más), con botones y volumen.", "Ce qui joue maintenant dans tout lecteur des contrôles multimédias de Windows (Spotify, YouTube dans le navigateur, etc.), avec boutons et volume.", "Was gerade in einem Player der Windows-Mediensteuerung läuft (Spotify, YouTube im Browser u. a.), mit Tasten und Lautstärke.", "O que está tocando agora em qualquer player dos controles de mídia do Windows (Spotify, YouTube no navegador e mais), com botões e volume.", "显示 Windows 媒体控件中任意播放器正在播放的内容（Spotify、浏览器中的 YouTube 等），带播放按钮和音量。" };
        if (!tr.ContainsKey("מוזיקה")) tr["מוזיקה"] = new[] { "Music", "Музыка", "الموسيقى", "Música", "Musique", "Musik", "Música", "音乐" };
        if (!tr.ContainsKey("מונע הזזה בטעות")) tr["מונע הזזה בטעות"] = new[] { "Prevents moving it by accident", "Защищает от случайного перемещения", "يمنع التحريك عن طريق الخطأ", "Evita moverlo por accidente", "Évite de le déplacer par erreur", "Verhindert versehentliches Verschieben", "Evita movê-lo sem querer", "防止误移动" };
        if (!tr.ContainsKey("מוצג על שולחן העבודה")) tr["מוצג על שולחן העבודה"] = new[] { "On the desktop", "На рабочем столе", "على سطح المكتب", "En el escritorio", "Sur le bureau", "Auf dem Desktop", "Na área de trabalho", "显示在桌面上" };
        if (!tr.ContainsKey("מוצמד לשולחן העבודה")) tr["מוצמד לשולחן העבודה"] = new[] { "pinned to the desktop", "закреплено на рабочем столе", "مثبت على سطح المكتب", "fijado en el escritorio", "épinglé sur le bureau", "an den Desktop angeheftet", "fixado na área de trabalho", "已固定到桌面" };
        if (!tr.ContainsKey("מושהה לרגע")) tr["מושהה לרגע"] = new[] { "paused for a moment", "ненадолго приостановлено", "متوقف مؤقتًا", "en pausa un momento", "en pause un instant", "kurz pausiert", "pausado por um momento", "暂时暂停" };
        if (!tr.ContainsKey("מזג אוויר")) tr["מזג אוויר"] = new[] { "Weather", "Погода", "الطقس", "Tiempo", "Météo", "Wetter", "Tempo", "天气" };
        if (!tr.ContainsKey("מזג האוויר עכשיו ותחזית לימים הקרובים.")) tr["מזג האוויר עכשיו ותחזית לימים הקרובים."] = new[] { "The weather now and the forecast for the next days.", "Погода сейчас и прогноз на ближайшие дни.", "الطقس الآن والتوقعات للأيام القادمة.", "El tiempo ahora y la previsión de los próximos días.", "La météo actuelle et les prévisions des prochains jours.", "Das Wetter jetzt und die Vorhersage für die nächsten Tage.", "O tempo agora e a previsão para os próximos dias.", "当前天气和未来几天的预报。" };
        if (!tr.ContainsKey("מחוגים")) tr["מחוגים"] = new[] { "Analog", "Стрелочные", "عقارب", "Analógico", "Analogique", "Analog", "Analógico", "指针" };
        if (!tr.ContainsKey("מחירים חיים של מניות, קרנות סל, מטבעות וקריפטו, עם גרפים, השוואה והצמדה לשולחן העבודה.")) tr["מחירים חיים של מניות, קרנות סל, מטבעות וקריפטו, עם גרפים, השוואה והצמדה לשולחן העבודה."] = new[] { "Live prices for stocks, ETFs, currencies and crypto, with charts, comparison and pinning to the desktop.", "Цены акций, ETF, валют и криптовалют в реальном времени, с графиками, сравнением и закреплением на рабочем столе.", "أسعار مباشرة للأسهم والصناديق والعملات والعملات المشفرة، مع رسوم بيانية ومقارنة وتثبيت على سطح المكتب.", "Precios en vivo de acciones, ETF, divisas y cripto, con gráficos, comparación y fijado en el escritorio.", "Cours en direct des actions, ETF, devises et cryptos, avec graphiques, comparaison et épinglage sur le bureau.", "Live-Kurse für Aktien, ETFs, Währungen und Krypto, mit Diagrammen, Vergleich und Anheften an den Desktop.", "Preços ao vivo de ações, ETFs, moedas e cripto, com gráficos, comparação e fixação na área de trabalho.", "股票、ETF、货币和加密货币的实时价格，支持图表、比较和固定到桌面。" };
        if (!tr.ContainsKey("מחפש…")) tr["מחפש…"] = new[] { "Searching…", "Поиск…", "جارٍ البحث…", "Buscando…", "Recherche…", "Suche…", "Pesquisando…", "正在搜索…" };
        if (!tr.ContainsKey("מינימלי")) tr["מינימלי"] = new[] { "Minimal", "Минимализм", "بسيط", "Minimalista", "Minimal", "Minimal", "Minimalista", "极简" };
        if (!tr.ContainsKey("מיקום אוטומטי")) tr["מיקום אוטומטי"] = new[] { "Automatic location", "Автоматическое местоположение", "موقع تلقائي", "Ubicación automática", "Position automatique", "Automatischer Standort", "Localização automática", "自动定位" };
        if (!tr.ContainsKey("מיקום על המסך")) tr["מיקום על המסך"] = new[] { "Position on screen", "Положение на экране", "الموضع على الشاشة", "Posición en pantalla", "Position à l'écran", "Position auf dem Bildschirm", "Posição na tela", "屏幕位置" };
        if (!tr.ContainsKey("מיקום")) tr["מיקום"] = new[] { "Position", "Положение", "الموضع", "Posición", "Position", "Position", "Posição", "位置" };
        if (!tr.ContainsKey("ממטרי שלג")) tr["ממטרי שלג"] = new[] { "Snow showers", "Снегопад", "زخات ثلجية", "Chubascos de nieve", "Averses de neige", "Schneeschauer", "Pancadas de neve", "阵雪" };
        if (!tr.ContainsKey("ממטרים")) tr["ממטרים"] = new[] { "Showers", "Ливни", "زخات", "Chubascos", "Averses", "Schauer", "Pancadas de chuva", "阵雨" };
        if (!tr.ContainsKey("מניות וקריפטו")) tr["מניות וקריפטו"] = new[] { "Stocks & crypto", "Акции и криптовалюта", "الأسهم والعملات المشفرة", "Acciones y cripto", "Actions et crypto", "Aktien & Krypto", "Ações e cripto", "股票与加密货币" };
        if (!tr.ContainsKey("מסך שני, למטה")) tr["מסך שני, למטה"] = new[] { "Second screen, bottom", "Второй экран, внизу", "الشاشة الثانية، أسفل", "Segunda pantalla, abajo", "Second écran, en bas", "Zweiter Bildschirm, unten", "Segunda tela, embaixo", "第二屏幕，下方" };
        if (!tr.ContainsKey("מסך שני, למעלה")) tr["מסך שני, למעלה"] = new[] { "Second screen, top", "Второй экран, вверху", "الشاشة الثانية، أعلى", "Segunda pantalla, arriba", "Second écran, en haut", "Zweiter Bildschirm, oben", "Segunda tela, em cima", "第二屏幕，上方" };
        if (!tr.ContainsKey("מעונן חלקית")) tr["מעונן חלקית"] = new[] { "Partly cloudy", "Переменная облачность", "غائم جزئيًا", "Parcialmente nublado", "Partiellement nuageux", "Teilweise bewölkt", "Parcialmente nublado", "局部多云" };
        if (!tr.ContainsKey("מעונן")) tr["מעונן"] = new[] { "Cloudy", "Облачно", "غائم", "Nublado", "Nuageux", "Bewölkt", "Nublado", "多云" };
        if (!tr.ContainsKey("מרגיש כמו")) tr["מרגיש כמו"] = new[] { "Feels like", "Ощущается как", "الإحساس", "Sensación", "Ressenti", "Gefühlt", "Sensação", "体感" };
        if (!tr.ContainsKey("נבחר: ")) tr["נבחר: "] = new[] { "Selected: ", "Выбрано: ", "المحدد: ", "Seleccionado: ", "Sélectionné : ", "Ausgewählt: ", "Selecionado: ", "已选择：" };
        if (!tr.ContainsKey("נעל מיקום")) tr["נעל מיקום"] = new[] { "Lock position", "Заблокировать положение", "قفل الموضع", "Bloquear posición", "Verrouiller la position", "Position sperren", "Bloquear posição", "锁定位置" };
        if (!tr.ContainsKey("נתונים: Yahoo Finance. בחלק מהבורסות המחירים באיחור של 15-20 דקות. לא ייעוץ השקעות.")) tr["נתונים: Yahoo Finance. בחלק מהבורסות המחירים באיחור של 15-20 דקות. לא ייעוץ השקעות."] = new[] { "Data: Yahoo Finance. Some exchanges are delayed by 15-20 minutes. Not investment advice.", "Данные: Yahoo Finance. На некоторых биржах задержка 15-20 минут. Не инвестиционный совет.", "البيانات: Yahoo Finance. بعض البورصات متأخرة 15-20 دقيقة. ليست نصيحة استثمارية.", "Datos: Yahoo Finance. Algunas bolsas tienen un retraso de 15-20 minutos. No es asesoramiento de inversión.", "Données : Yahoo Finance. Certaines places sont différées de 15-20 minutes. Pas un conseil en investissement.", "Daten: Yahoo Finance. Manche Börsen sind 15-20 Minuten verzögert. Keine Anlageberatung.", "Dados: Yahoo Finance. Algumas bolsas têm atraso de 15-20 minutos. Não é recomendação de investimento.", "数据：Yahoo Finance。部分交易所延迟 15-20 分钟。不构成投资建议。" };
        if (!tr.ContainsKey("סופת רעמים")) tr["סופת רעמים"] = new[] { "Thunderstorm", "Гроза", "عاصفة رعدية", "Tormenta", "Orage", "Gewitter", "Tempestade", "雷暴" };
        if (!tr.ContainsKey("עיצוב השעון")) tr["עיצוב השעון"] = new[] { "Clock design", "Вид часов", "تصميم الساعة", "Diseño del reloj", "Style de l'horloge", "Uhrendesign", "Design do relógio", "时钟样式" };
        if (!tr.ContainsKey("עיצוב")) tr["עיצוב"] = new[] { "Design", "Оформление", "التصميم", "Diseño", "Style", "Design", "Design", "样式" };
        if (!tr.ContainsKey("עיר")) tr["עיר"] = new[] { "City", "Город", "المدينة", "Ciudad", "Ville", "Stadt", "Cidade", "城市" };
        if (!tr.ContainsKey("ערפל")) tr["ערפל"] = new[] { "Fog", "Туман", "ضباب", "Niebla", "Brouillard", "Nebel", "Neblina", "雾" };
        if (!tr.ContainsKey("פתח גרף")) tr["פתח גרף"] = new[] { "Open chart", "Открыть график", "فتح الرسم البياني", "Abrir gráfico", "Ouvrir le graphique", "Diagramm öffnen", "Abrir gráfico", "打开图表" };
        if (!tr.ContainsKey("פתח מניות וקריפטו")) tr["פתח מניות וקריפטו"] = new[] { "Open Stocks & crypto", "Открыть «Акции и криптовалюта»", "فتح الأسهم والعملات المشفرة", "Abrir Acciones y cripto", "Ouvrir Actions et crypto", "Aktien & Krypto öffnen", "Abrir Ações e cripto", "打开股票与加密货币" };
        if (!tr.ContainsKey("צבע הדגשה")) tr["צבע הדגשה"] = new[] { "Accent color", "Цвет акцента", "لون التمييز", "Color de acento", "Couleur d'accent", "Akzentfarbe", "Cor de destaque", "强调色" };
        if (!tr.ContainsKey("קמ\"ש")) tr["קמ\"ש"] = new[] { "km/h", "км/ч", "كم/س", "km/h", "km/h", "km/h", "km/h", "公里/时" };
        if (!tr.ContainsKey("רוח")) tr["רוח"] = new[] { "Wind", "Ветер", "الرياح", "Viento", "Vent", "Wind", "Vento", "风" };
        if (!tr.ContainsKey("רשימת המעקב")) tr["רשימת המעקב"] = new[] { "Watchlist", "Список отслеживания", "قائمة المتابعة", "Lista de seguimiento", "Liste de suivi", "Watchlist", "Lista de acompanhamento", "关注列表" };
        if (!tr.ContainsKey("שום דבר לא מתנגן")) tr["שום דבר לא מתנגן"] = new[] { "Nothing playing", "Ничего не играет", "لا شيء قيد التشغيل", "No se reproduce nada", "Rien en lecture", "Es läuft nichts", "Nada tocando", "没有正在播放的内容" };
        if (!tr.ContainsKey("שורות בווידג'ט")) tr["שורות בווידג'ט"] = new[] { "Rows in the widget", "Строк в виджете", "الصفوف في الأداة", "Filas en el widget", "Lignes dans le widget", "Zeilen im Widget", "Linhas no widget", "小组件行数" };
        if (!tr.ContainsKey("שלג")) tr["שלג"] = new[] { "Snow", "Снег", "ثلج", "Nieve", "Neige", "Schnee", "Neve", "雪" };
        if (!tr.ContainsKey("שעון 24 שעות")) tr["שעון 24 שעות"] = new[] { "24-hour clock", "24-часовой формат", "ساعة 24 ساعة", "Reloj de 24 horas", "Format 24 heures", "24-Stunden-Format", "Relógio de 24 horas", "24 小时制" };
        if (!tr.ContainsKey("שעון על שולחן העבודה בכמה עיצובים.")) tr["שעון על שולחן העבודה בכמה עיצובים."] = new[] { "A desktop clock in several designs.", "Часы на рабочем столе в нескольких вариантах.", "ساعة على سطح المكتب بعدة تصميمات.", "Un reloj de escritorio con varios diseños.", "Une horloge de bureau en plusieurs styles.", "Eine Desktop-Uhr in mehreren Designs.", "Um relógio na área de trabalho em vários designs.", "多种样式的桌面时钟。" };
        if (!tr.ContainsKey("שעון")) tr["שעון"] = new[] { "Clock", "Часы", "الساعة", "Reloj", "Horloge", "Uhr", "Relógio", "时钟" };
        if (!tr.ContainsKey("שקוף")) tr["שקוף"] = new[] { "Transparent", "Прозрачный", "شفاف", "Transparente", "Transparent", "Transparent", "Transparente", "透明" };
        if (!tr.ContainsKey("שקיפות הרקע")) tr["שקיפות הרקע"] = new[] { "Background opacity", "Непрозрачность фона", "عتامة الخلفية", "Opacidad del fondo", "Opacité du fond", "Hintergrund-Deckkraft", "Opacidade do fundo", "背景不透明度" };
        if (!tr.ContainsKey("תצוגה")) tr["תצוגה"] = new[] { "Display", "Вид", "العرض", "Visualización", "Affichage", "Anzeige", "Exibição", "显示" };
        if (!tr.ContainsKey("עיר וארץ")) tr["עיר וארץ"] = new[] { "City and country", "Город и страна", "المدينة والبلد", "Ciudad y país", "Ville et pays", "Stadt und Land", "Cidade e país", "城市和国家" };
        if (!tr.ContainsKey("כל עיר בעולם. אפשר להוסיף פסיק וארץ, למשל: פריז, צרפת")) tr["כל עיר בעולם. אפשר להוסיף פסיק וארץ, למשל: פריז, צרפת"] = new[] { "Any city in the world. You can add a comma and a country, e.g. Paris, France", "Любой город мира. Можно добавить запятую и страну, например: Париж, Франция", "أي مدينة في العالم. يمكنك إضافة فاصلة ثم البلد، مثل: باريس، فرنسا", "Cualquier ciudad del mundo. Puedes añadir una coma y el país, p. ej.: París, Francia", "N'importe quelle ville du monde. Ajoutez une virgule et un pays, ex. : Paris, France", "Jede Stadt der Welt. Du kannst ein Komma und ein Land anhängen, z. B. Paris, Frankreich", "Qualquer cidade do mundo. Você pode adicionar uma vírgula e o país, ex.: Paris, França", "世界上任何城市。可以加逗号和国家，例如：巴黎, 法国" };
        if (!tr.ContainsKey("מעבד")) tr["מעבד"] = new[] { "CPU", "Процессор", "المعالج", "CPU", "Processeur", "CPU", "CPU", "处理器" };
        if (!tr.ContainsKey("זיכרון")) tr["זיכרון"] = new[] { "Memory", "Память", "الذاكرة", "Memoria", "Mémoire", "Arbeitsspeicher", "Memória", "内存" };
        if (!tr.ContainsKey("דיסק")) tr["דיסק"] = new[] { "Disk", "Диск", "القرص", "Disco", "Disque", "Laufwerk", "Disco", "磁盘" };
        if (!tr.ContainsKey("{0} פנויים")) tr["{0} פנויים"] = new[] { "{0} free", "свободно {0}", "{0} متاحة", "{0} libres", "{0} libres", "{0} frei", "{0} livres", "可用 {0}" };
        if (!tr.ContainsKey("פתק ריק. לחיצה כפולה כדי לכתוב בו.")) tr["פתק ריק. לחיצה כפולה כדי לכתוב בו."] = new[] { "Empty note. Double-click to write in it.", "Пустая заметка. Дважды щёлкните, чтобы написать.", "ملاحظة فارغة. انقر نقرًا مزدوجًا للكتابة فيها.", "Nota vacía. Haz doble clic para escribir.", "Note vide. Double-cliquez pour écrire.", "Leere Notiz. Doppelklicken zum Schreiben.", "Nota vazia. Clique duas vezes para escrever.", "空便笺。双击即可书写。" };
        if (!tr.ContainsKey("פתק")) tr["פתק"] = new[] { "Note", "Заметка", "ملاحظة", "Nota", "Note", "Notiz", "Nota", "便笺" };
        if (!tr.ContainsKey("הפסקה")) tr["הפסקה"] = new[] { "Break", "Перерыв", "استراحة", "Descanso", "Pause", "Pause", "Pausa", "休息" };
        if (!tr.ContainsKey("עבודה")) tr["עבודה"] = new[] { "Focus", "Работа", "عمل", "Trabajo", "Travail", "Arbeit", "Foco", "专注" };
        if (!tr.ContainsKey("טיימר")) tr["טיימר"] = new[] { "Timer", "Таймер", "مؤقت", "Temporizador", "Minuteur", "Timer", "Temporizador", "计时器" };
        if (!tr.ContainsKey("מוכן")) tr["מוכן"] = new[] { "Ready", "Готов", "جاهز", "Listo", "Prêt", "Bereit", "Pronto", "就绪" };
        if (!tr.ContainsKey("מושהה")) tr["מושהה"] = new[] { "Paused", "Пауза", "متوقف مؤقتًا", "En pausa", "En pause", "Pausiert", "Pausado", "已暂停" };
        if (!tr.ContainsKey("ביצועי המחשב")) tr["ביצועי המחשב"] = new[] { "PC performance", "Производительность ПК", "أداء الكمبيوتر", "Rendimiento del PC", "Performances du PC", "PC-Leistung", "Desempenho do PC", "电脑性能" };
        if (!tr.ContainsKey("טיימר ופומודורו")) tr["טיימר ופומודורו"] = new[] { "Timer & Pomodoro", "Таймер и помодоро", "مؤقت وبومودورو", "Temporizador y Pomodoro", "Minuteur et Pomodoro", "Timer & Pomodoro", "Temporizador e Pomodoro", "计时器和番茄钟" };
        if (!tr.ContainsKey("לוח שנה")) tr["לוח שנה"] = new[] { "Calendar", "Календарь", "التقويم", "Calendario", "Calendrier", "Kalender", "Calendário", "日历" };
        if (!tr.ContainsKey("כמה המעבד, הזיכרון והדיסקים בשימוש עכשיו.")) tr["כמה המעבד, הזיכרון והדיסקים בשימוש עכשיו."] = new[] { "How much CPU, memory and disk space is in use right now.", "Сколько сейчас используется процессора, памяти и дисков.", "مقدار استخدام المعالج والذاكرة والأقراص الآن.", "Cuánto CPU, memoria y disco se usa ahora mismo.", "L'utilisation actuelle du processeur, de la mémoire et des disques.", "Wie viel CPU, Arbeitsspeicher und Speicherplatz gerade genutzt wird.", "Quanto de CPU, memória e disco está em uso agora.", "当前处理器、内存和磁盘的使用情况。" };
        if (!tr.ContainsKey("פתק קטן על שולחן העבודה. כותבים בו כאן, או בלחיצה כפולה עליו.")) tr["פתק קטן על שולחן העבודה. כותבים בו כאן, או בלחיצה כפולה עליו."] = new[] { "A small note on the desktop. Write in it here, or double-click it.", "Небольшая заметка на рабочем столе. Пишите здесь или дважды щёлкните по ней.", "ملاحظة صغيرة على سطح المكتب. اكتب فيها هنا أو انقر عليها نقرًا مزدوجًا.", "Una pequeña nota en el escritorio. Escribe aquí o haz doble clic en ella.", "Une petite note sur le bureau. Écrivez ici ou double-cliquez dessus.", "Eine kleine Notiz auf dem Desktop. Hier schreiben oder doppelt darauf klicken.", "Uma pequena nota na área de trabalho. Escreva aqui ou clique duas vezes nela.", "桌面上的小便笺。在这里书写，或双击便笺。" };
        if (!tr.ContainsKey("טיימר עם התחל, השהה ואיפוס, או פומודורו: עבודה והפסקה לסירוגין.")) tr["טיימר עם התחל, השהה ואיפוס, או פומודורו: עבודה והפסקה לסירוגין."] = new[] { "A timer with start, pause and reset, or Pomodoro: focus and breaks in turns.", "Таймер со стартом, паузой и сбросом или помодоро: работа и перерывы по очереди.", "مؤقت مع بدء وإيقاف مؤقت وإعادة ضبط، أو بومودورو: عمل واستراحة بالتناوب.", "Un temporizador con iniciar, pausar y reiniciar, o Pomodoro: trabajo y descansos alternos.", "Un minuteur avec démarrer, pause et réinitialiser, ou Pomodoro : travail et pauses en alternance.", "Ein Timer mit Start, Pause und Zurücksetzen oder Pomodoro: Arbeit und Pausen im Wechsel.", "Um temporizador com iniciar, pausar e zerar, ou Pomodoro: foco e pausas alternados.", "带开始、暂停和重置的计时器，或番茄钟：专注与休息交替进行。" };
        if (!tr.ContainsKey("לוח שנה חודשי עם התאריך העברי.")) tr["לוח שנה חודשי עם התאריך העברי."] = new[] { "A monthly calendar with the Hebrew date.", "Календарь на месяц с еврейской датой.", "تقويم شهري مع التاريخ العبري.", "Un calendario mensual con la fecha hebrea.", "Un calendrier mensuel avec la date hébraïque.", "Ein Monatskalender mit dem hebräischen Datum.", "Um calendário mensal com a data hebraica.", "带希伯来历日期的月历。" };
        if (!tr.ContainsKey("המספרים מתעדכנים כל 2 שניות. הווידג'ט רק קורא נתונים מ-Windows ולא משנה כלום.")) tr["המספרים מתעדכנים כל 2 שניות. הווידג'ט רק קורא נתונים מ-Windows ולא משנה כלום."] = new[] { "The numbers update every 2 seconds. The widget only reads data from Windows and changes nothing.", "Цифры обновляются каждые 2 секунды. Виджет только читает данные Windows и ничего не меняет.", "تتحدث الأرقام كل ثانيتين. الأداة تقرأ البيانات من Windows فقط ولا تغيّر شيئًا.", "Los números se actualizan cada 2 segundos. El widget solo lee datos de Windows y no cambia nada.", "Les chiffres se mettent à jour toutes les 2 secondes. Le widget lit seulement les données de Windows et ne modifie rien.", "Die Werte werden alle 2 Sekunden aktualisiert. Das Widget liest nur Daten von Windows und ändert nichts.", "Os números são atualizados a cada 2 segundos. O widget apenas lê dados do Windows e não altera nada.", "数字每 2 秒更新一次。小组件只读取 Windows 数据，不做任何更改。" };
        if (!tr.ContainsKey("מה כתוב בפתק")) tr["מה כתוב בפתק"] = new[] { "Note text", "Текст заметки", "نص الملاحظة", "Texto de la nota", "Texte de la note", "Notiztext", "Texto da nota", "便笺内容" };
        if (!tr.ContainsKey("נשמר לבד תוך כדי כתיבה.")) tr["נשמר לבד תוך כדי כתיבה."] = new[] { "Saved automatically as you type.", "Сохраняется автоматически при вводе.", "يُحفظ تلقائيًا أثناء الكتابة.", "Se guarda automáticamente mientras escribes.", "Enregistré automatiquement pendant la saisie.", "Wird beim Tippen automatisch gespeichert.", "Salvo automaticamente enquanto você digita.", "输入时自动保存。" };
        if (!tr.ContainsKey("זמן עבודה")) tr["זמן עבודה"] = new[] { "Focus time", "Время работы", "وقت العمل", "Tiempo de trabajo", "Temps de travail", "Arbeitszeit", "Tempo de foco", "专注时长" };
        if (!tr.ContainsKey("אורך הטיימר")) tr["אורך הטיימר"] = new[] { "Timer length", "Длительность таймера", "مدة المؤقت", "Duración del temporizador", "Durée du minuteur", "Timerdauer", "Duração do temporizador", "计时时长" };
        if (!tr.ContainsKey("{0} דק'")) tr["{0} דק'"] = new[] { "{0} min", "{0} мин", "{0} د", "{0} min", "{0} min", "{0} Min.", "{0} min", "{0} 分钟" };
        if (!tr.ContainsKey("פומודורו")) tr["פומודורו"] = new[] { "Pomodoro", "Помодоро", "بومودورو", "Pomodoro", "Pomodoro", "Pomodoro", "Pomodoro", "番茄钟" };
        if (!tr.ContainsKey("עבודה והפסקה לסירוגין, עם צליל בסוף כל שלב.")) tr["עבודה והפסקה לסירוגין, עם צליל בסוף כל שלב."] = new[] { "Focus and breaks in turns, with a sound at the end of each phase.", "Работа и перерывы по очереди, со звуком в конце каждого этапа.", "عمل واستراحة بالتناوب، مع صوت في نهاية كل مرحلة.", "Trabajo y descansos alternos, con un sonido al final de cada fase.", "Travail et pauses en alternance, avec un son à la fin de chaque phase.", "Arbeit und Pausen im Wechsel, mit einem Ton am Ende jeder Phase.", "Foco e pausas alternados, com um som no fim de cada fase.", "专注与休息交替进行，每个阶段结束时有提示音。" };
        if (!tr.ContainsKey("זמן הפסקה")) tr["זמן הפסקה"] = new[] { "Break time", "Время перерыва", "وقت الاستراحة", "Tiempo de descanso", "Temps de pause", "Pausenzeit", "Tempo de pausa", "休息时长" };
        if (!tr.ContainsKey("תאריך עברי")) tr["תאריך עברי"] = new[] { "Hebrew date", "Еврейская дата", "التاريخ العبري", "Fecha hebrea", "Date hébraïque", "Hebräisches Datum", "Data hebraica", "希伯来历日期" };
        if (!tr.ContainsKey("מציג גם את התאריך העברי של היום ושל כל יום בחודש.")) tr["מציג גם את התאריך העברי של היום ושל כל יום בחודש."] = new[] { "Also shows the Hebrew date for today and for every day of the month.", "Также показывает еврейскую дату сегодня и каждого дня месяца.", "يعرض أيضًا التاريخ العبري لليوم ولكل يوم في الشهر.", "También muestra la fecha hebrea de hoy y de cada día del mes.", "Affiche aussi la date hébraïque du jour et de chaque jour du mois.", "Zeigt auch das hebräische Datum von heute und jedem Tag des Monats.", "Também mostra a data hebraica de hoje e de cada dia do mês.", "同时显示今天及本月每一天的希伯来历日期。" };
        if (!tr.ContainsKey("כרטיס מסך")) tr["כרטיס מסך"] = new[] { "GPU", "Видеокарта", "بطاقة الرسومات", "GPU", "Carte graphique", "Grafikkarte", "Placa de vídeo", "显卡" };
        if (!tr.ContainsKey("לא נבחרו מדדים. בחר מה להציג בהגדרות הווידג'ט.")) tr["לא נבחרו מדדים. בחר מה להציג בהגדרות הווידג'ט."] = new[] { "No metrics selected. Choose what to show in the widget settings.", "Показатели не выбраны. Выберите их в настройках виджета.", "لم يتم اختيار مقاييس. اختر ما تريد عرضه في إعدادات الأداة.", "No hay métricas seleccionadas. Elige qué mostrar en los ajustes del widget.", "Aucune mesure choisie. Choisissez quoi afficher dans les réglages du widget.", "Keine Messwerte gewählt. Wähle sie in den Widget-Einstellungen aus.", "Nenhuma métrica selecionada. Escolha o que mostrar nas configurações do widget.", "未选择任何指标。请在小组件设置中选择要显示的内容。" };
        if (!tr.ContainsKey("דיסקים")) tr["דיסקים"] = new[] { "Disks", "Диски", "الأقراص", "Discos", "Disques", "Laufwerke", "Discos", "磁盘" };
        if (!tr.ContainsKey("טמפרטורות")) tr["טמפרטורות"] = new[] { "Temperatures", "Температуры", "درجات الحرارة", "Temperaturas", "Températures", "Temperaturen", "Temperaturas", "温度" };
        if (!tr.ContainsKey("כמה מהמעבד בשימוש.")) tr["כמה מהמעבד בשימוש."] = new[] { "How much of the CPU is in use.", "Загрузка процессора.", "مقدار استخدام المعالج.", "Cuánto se usa el procesador.", "Utilisation du processeur.", "Wie stark der Prozessor ausgelastet ist.", "Quanto do processador está em uso.", "处理器使用率。" };
        if (!tr.ContainsKey("שימוש בכרטיס המסך וזיכרון הכרטיס.")) tr["שימוש בכרטיס המסך וזיכרון הכרטיס."] = new[] { "GPU usage and GPU memory.", "Загрузка видеокарты и её память.", "استخدام بطاقة الرسومات وذاكرتها.", "Uso de la GPU y su memoria.", "Utilisation de la carte graphique et sa mémoire.", "Grafikkarten-Auslastung und -Speicher.", "Uso da placa de vídeo e da memória dela.", "显卡使用率和显存。" };
        if (!tr.ContainsKey("כמה זיכרון RAM בשימוש.")) tr["כמה זיכרון RAM בשימוש."] = new[] { "How much RAM is in use.", "Сколько оперативной памяти занято.", "مقدار ذاكرة RAM المستخدمة.", "Cuánta RAM se usa.", "Quantité de RAM utilisée.", "Wie viel Arbeitsspeicher belegt ist.", "Quanta RAM está em uso.", "内存使用量。" };
        if (!tr.ContainsKey("מקום פנוי בכל דיסק.")) tr["מקום פנוי בכל דיסק."] = new[] { "Free space on each disk.", "Свободное место на каждом диске.", "المساحة الفارغة في كل قرص.", "Espacio libre en cada disco.", "Espace libre sur chaque disque.", "Freier Platz auf jedem Laufwerk.", "Espaço livre em cada disco.", "每个磁盘的可用空间。" };
        if (!tr.ContainsKey("מעלות קטנות ליד המדד, כשאפשר לקרוא אותן.")) tr["מעלות קטנות ליד המדד, כשאפשר לקרוא אותן."] = new[] { "Small degree readings next to the metric, when they can be read.", "Небольшие значения температуры рядом с показателем, если их можно прочитать.", "درجات حرارة صغيرة بجانب المقياس عندما يمكن قراءتها.", "Grados pequeños junto a la métrica, cuando se pueden leer.", "Petites températures à côté de la mesure, quand elles sont lisibles.", "Kleine Gradanzeige neben dem Messwert, wenn sie lesbar ist.", "Graus pequenos ao lado da métrica, quando é possível lê-los.", "在可读取时，于指标旁显示小号温度。" };
        if (!tr.ContainsKey("טמפרטורת כרטיס המסך: זמינה.")) tr["טמפרטורת כרטיס המסך: זמינה."] = new[] { "GPU temperature: available.", "Температура видеокарты: доступна.", "درجة حرارة بطاقة الرسومات: متاحة.", "Temperatura de la GPU: disponible.", "Température de la carte graphique : disponible.", "Grafikkarten-Temperatur: verfügbar.", "Temperatura da placa de vídeo: disponível.", "显卡温度：可用。" };
        if (!tr.ContainsKey("טמפרטורת כרטיס המסך: לא זמינה במחשב הזה.")) tr["טמפרטורת כרטיס המסך: לא זמינה במחשב הזה."] = new[] { "GPU temperature: not available on this PC.", "Температура видеокарты: недоступна на этом ПК.", "درجة حرارة بطاقة الرسومات: غير متاحة على هذا الجهاز.", "Temperatura de la GPU: no disponible en este PC.", "Température de la carte graphique : indisponible sur ce PC.", "Grafikkarten-Temperatur: auf diesem PC nicht verfügbar.", "Temperatura da placa de vídeo: indisponível neste PC.", "显卡温度：此电脑不可用。" };
        if (!tr.ContainsKey("טמפרטורת המעבד והזיכרון: Windows לא מאפשר לקרוא אותן בלי הרשאות מנהל או התקנת מנהל התקן, ולכן הן לא מוצגות.")) tr["טמפרטורת המעבד והזיכרון: Windows לא מאפשר לקרוא אותן בלי הרשאות מנהל או התקנת מנהל התקן, ולכן הן לא מוצגות."] = new[] { "CPU and memory temperature: Windows doesn't allow reading them without admin rights or installing a driver, so they aren't shown.", "Температура процессора и памяти: Windows не даёт читать их без прав администратора или установки драйвера, поэтому они не показываются.", "درجة حرارة المعالج والذاكرة: لا يسمح Windows بقراءتها دون صلاحيات المسؤول أو تثبيت برنامج تشغيل، لذا لا تُعرض.", "Temperatura del procesador y la memoria: Windows no permite leerlas sin permisos de administrador o sin instalar un controlador, por eso no se muestran.", "Température du processeur et de la mémoire : Windows ne permet pas de les lire sans droits d'administrateur ni pilote, elles ne sont donc pas affichées.", "CPU- und Speichertemperatur: Windows erlaubt das Auslesen nicht ohne Administratorrechte oder einen Treiber, daher werden sie nicht angezeigt.", "Temperatura do processador e da memória: o Windows não permite lê-las sem direitos de administrador ou sem instalar um driver, por isso não são mostradas.", "处理器和内存温度：Windows 不允许在没有管理员权限或安装驱动的情况下读取，因此不显示。" };
        if (!tr.ContainsKey("רק השבוע")) tr["רק השבוע"] = new[] { "This week only", "Только эта неделя", "هذا الأسبوع فقط", "Solo esta semana", "Cette semaine seulement", "Nur diese Woche", "Só esta semana", "仅本周" };
        if (!tr.ContainsKey("גרסה קטנה של לוח השנה שמציגה רק את השבוע הנוכחי.")) tr["גרסה קטנה של לוח השנה שמציגה רק את השבוע הנוכחי."] = new[] { "A small version of the calendar that shows only the current week.", "Компактный календарь, показывающий только текущую неделю.", "نسخة صغيرة من التقويم تعرض الأسبوع الحالي فقط.", "Una versión pequeña del calendario que muestra solo la semana actual.", "Une petite version du calendrier qui n'affiche que la semaine en cours.", "Eine kleine Kalenderansicht, die nur die aktuelle Woche zeigt.", "Uma versão pequena do calendário que mostra só a semana atual.", "只显示本周的小型日历。" };
        if (!tr.ContainsKey("{0} השמעות")) tr["{0} השמעות"] = new[] { "{0} plays", "{0} прослушиваний", "{0} تشغيلات", "{0} reproducciones", "{0} écoutes", "{0} Wiedergaben", "{0} reproduções", "{0} 次播放" };
        if (!tr.ContainsKey("{0} שע' {1} דק'")) tr["{0} שע' {1} דק'"] = new[] { "{0} h {1} min", "{0} ч {1} мин", "{0} س {1} د", "{0} h {1} min", "{0} h {1} min", "{0} Std. {1} Min.", "{0} h {1} min", "{0} 小时 {1} 分钟" };
        if (!tr.ContainsKey("אמנים מובילים")) tr["אמנים מובילים"] = new[] { "Top artists", "Топ исполнителей", "أبرز الفنانين", "Artistas principales", "Artistes les plus écoutés", "Top-Künstler", "Principais artistas", "热门艺人" };
        if (!tr.ContainsKey("שירים מובילים")) tr["שירים מובילים"] = new[] { "Top songs", "Топ песен", "أبرز الأغاني", "Canciones principales", "Titres les plus écoutés", "Top-Songs", "Principais músicas", "热门歌曲" };
        if (!tr.ContainsKey("ההיסטוריה מתחילה מהרגע שהפעלת את הווידג'ט הזה או את ווידג'ט המוזיקה, ונשמרת רק כשאחד מהם פועל. שיר נספר אחרי 30 שניות האזנה.")) tr["ההיסטוריה מתחילה מהרגע שהפעלת את הווידג'ט הזה או את ווידג'ט המוזיקה, ונשמרת רק כשאחד מהם פועל. שיר נספר אחרי 30 שניות האזנה."] = new[] { "History starts from when you turned on this widget or the music widget, and is saved only while one of them is on. A song counts after 30 seconds of listening.", "История начинается с момента включения этого виджета или виджета музыки и сохраняется, только пока один из них включён. Песня засчитывается после 30 секунд прослушивания.", "يبدأ السجل من لحظة تشغيل هذه الأداة أو أداة الموسيقى، ويُحفظ فقط أثناء تشغيل إحداهما. تُحتسب الأغنية بعد 30 ثانية من الاستماع.", "El historial empieza cuando activas este widget o el de música, y solo se guarda mientras uno de ellos está activo. Una canción cuenta tras 30 segundos de escucha.", "L'historique commence quand vous activez ce widget ou le widget musique, et n'est enregistré que lorsque l'un d'eux est actif. Un titre compte après 30 secondes d'écoute.", "Der Verlauf beginnt, wenn du dieses Widget oder das Musik-Widget einschaltest, und wird nur gespeichert, solange eines davon an ist. Ein Song zählt nach 30 Sekunden Hören.", "O histórico começa quando você ativa este widget ou o widget de música, e só é salvo enquanto um deles está ativo. Uma música conta após 30 segundos de escuta.", "历史记录从你打开此小组件或音乐小组件时开始，只在其中一个开启时保存。一首歌听满 30 秒才计入。" };
        if (!tr.ContainsKey("ההיסטוריה נשמרת רק במחשב הזה (בתיקייה של DeskPods) ולא נשלחת לשום מקום.")) tr["ההיסטוריה נשמרת רק במחשב הזה (בתיקייה של DeskPods) ולא נשלחת לשום מקום."] = new[] { "History is saved only on this PC (in the DeskPods folder) and is never sent anywhere.", "История хранится только на этом ПК (в папке DeskPods) и никуда не отправляется.", "يُحفظ السجل على هذا الجهاز فقط (في مجلد DeskPods) ولا يُرسل إلى أي مكان.", "El historial se guarda solo en este PC (en la carpeta de DeskPods) y nunca se envía a ningún sitio.", "L'historique est enregistré uniquement sur ce PC (dans le dossier DeskPods) et n'est jamais envoyé nulle part.", "Der Verlauf wird nur auf diesem PC gespeichert (im DeskPods-Ordner) und nirgendwohin gesendet.", "O histórico é salvo só neste PC (na pasta do DeskPods) e nunca é enviado a lugar nenhum.", "历史记录只保存在这台电脑上（DeskPods 文件夹中），绝不会发送到任何地方。" };
        if (!tr.ContainsKey("הכל")) tr["הכל"] = new[] { "All time", "Всё время", "كل الأوقات", "Todo", "Depuis le début", "Gesamt", "Tudo", "全部" };
        if (!tr.ContainsKey("חודש")) tr["חודש"] = new[] { "Month", "Месяц", "شهر", "Mes", "Mois", "Monat", "Mês", "月" };
        if (!tr.ContainsKey("שבוע")) tr["שבוע"] = new[] { "Week", "Неделя", "أسبوع", "Semana", "Semaine", "Woche", "Semana", "周" };
        if (!tr.ContainsKey("כמה המעבד, כרטיס המסך, הזיכרון והדיסקים בשימוש עכשיו, עם טמפרטורות.")) tr["כמה המעבד, כרטיס המסך, הזיכרון והדיסקים בשימוש עכשיו, עם טמפרטורות."] = new[] { "How much the CPU, GPU, memory and disks are in use right now, with temperatures.", "Загрузка процессора, видеокарты, памяти и дисков сейчас, с температурами.", "مقدار استخدام المعالج وبطاقة الرسومات والذاكرة والأقراص الآن، مع درجات الحرارة.", "Cuánto se usan ahora el procesador, la GPU, la memoria y los discos, con temperaturas.", "Utilisation actuelle du processeur, de la carte graphique, de la mémoire et des disques, avec les températures.", "Aktuelle Auslastung von Prozessor, Grafikkarte, Arbeitsspeicher und Laufwerken, mit Temperaturen.", "Quanto o processador, a placa de vídeo, a memória e os discos estão em uso agora, com temperaturas.", "处理器、显卡、内存和磁盘当前的使用情况，以及温度。" };
        if (!tr.ContainsKey("מוחק את כל היסטוריית ההאזנה מהמחשב.")) tr["מוחק את כל היסטוריית ההאזנה מהמחשב."] = new[] { "Deletes all listening history from this PC.", "Удаляет всю историю прослушивания с этого ПК.", "يحذف كل سجل الاستماع من هذا الجهاز.", "Borra todo el historial de escucha de este PC.", "Supprime tout l'historique d'écoute de ce PC.", "Löscht den gesamten Hörverlauf von diesem PC.", "Apaga todo o histórico de escuta deste PC.", "从这台电脑删除所有收听历史。" };
        if (!tr.ContainsKey("מתי זה נשמר")) tr["מתי זה נשמר"] = new[] { "When it's saved", "Когда сохраняется", "متى يُحفظ", "Cuándo se guarda", "Quand c'est enregistré", "Wann gespeichert wird", "Quando é salvo", "何时保存" };
        if (!tr.ContainsKey("נקה היסטוריה")) tr["נקה היסטוריה"] = new[] { "Clear history", "Очистить историю", "مسح السجل", "Borrar historial", "Effacer l'historique", "Verlauf löschen", "Limpar histórico", "清除历史" };
        if (!tr.ContainsKey("סיכום פרטי של מה ששמעת במחשב הזה: השירים והאמנים המובילים וכמה זמן האזנת.")) tr["סיכום פרטי של מה ששמעת במחשב הזה: השירים והאמנים המובילים וכמה זמן האזנת."] = new[] { "A private summary of what you listened to on this PC: top songs and artists and how long you listened.", "Личная сводка того, что вы слушали на этом ПК: топ песен и исполнителей и сколько времени вы слушали.", "ملخص خاص لما استمعت إليه على هذا الجهاز: أبرز الأغاني والفنانين ومدة الاستماع.", "Un resumen privado de lo que escuchaste en este PC: canciones y artistas principales y cuánto tiempo escuchaste.", "Un résumé privé de ce que vous avez écouté sur ce PC : titres et artistes favoris, et temps d'écoute.", "Eine private Übersicht, was du auf diesem PC gehört hast: Top-Songs, Top-Künstler und Hördauer.", "Um resumo privado do que você ouviu neste PC: principais músicas e artistas e quanto tempo ouviu.", "这台电脑上收听内容的私人总结：热门歌曲、热门艺人和收听时长。" };
        if (!tr.ContainsKey("עוד אין היסטוריה. ההיסטוריה נשמרת רק מהרגע שהווידג'ט הופעל, ושיר נספר אחרי 30 שניות האזנה.")) tr["עוד אין היסטוריה. ההיסטוריה נשמרת רק מהרגע שהווידג'ט הופעל, ושיר נספר אחרי 30 שניות האזנה."] = new[] { "No history yet. History is saved only from when the widget was turned on, and a song counts after 30 seconds of listening.", "Истории пока нет. Она сохраняется только с момента включения виджета, а песня засчитывается после 30 секунд прослушивания.", "لا يوجد سجل بعد. يُحفظ السجل فقط من لحظة تشغيل الأداة، وتُحتسب الأغنية بعد 30 ثانية من الاستماع.", "Aún no hay historial. Solo se guarda desde que se activó el widget, y una canción cuenta tras 30 segundos de escucha.", "Pas encore d'historique. Il n'est enregistré qu'à partir de l'activation du widget, et un titre compte après 30 secondes d'écoute.", "Noch kein Verlauf. Er wird erst ab dem Einschalten des Widgets gespeichert, und ein Song zählt nach 30 Sekunden Hören.", "Ainda não há histórico. Ele só é salvo a partir de quando o widget foi ativado, e uma música conta após 30 segundos de escuta.", "还没有历史记录。只从小组件开启时开始保存，一首歌听满 30 秒才计入。" };
        if (!tr.ContainsKey("פרטיות")) tr["פרטיות"] = new[] { "Privacy", "Конфиденциальность", "الخصوصية", "Privacidad", "Confidentialité", "Datenschutz", "Privacidade", "隐私" };
        if (!tr.ContainsKey("סיכום האזנה")) tr["סיכום האזנה"] = new[] { "Listening summary", "Сводка прослушивания", "ملخص الاستماع", "Resumen de escucha", "Résumé d'écoute", "Hörübersicht", "Resumo de audição", "收听总结" };
        if (!tr.ContainsKey("{0} ימים {1:00}:{2:00}:{3:00}")) tr["{0} ימים {1:00}:{2:00}:{3:00}"] = new[] { "{0} days {1:00}:{2:00}:{3:00}", "{0} дн. {1:00}:{2:00}:{3:00}", "{0} أيام {1:00}:{2:00}:{3:00}", "{0} días {1:00}:{2:00}:{3:00}", "{0} j {1:00}:{2:00}:{3:00}", "{0} Tage {1:00}:{2:00}:{3:00}", "{0} dias {1:00}:{2:00}:{3:00}", "{0} 天 {1:00}:{2:00}:{3:00}" };
        if (!tr.ContainsKey("אי אפשר לטעון את הקטלוג כרגע.")) tr["אי אפשר לטעון את הקטלוג כרגע."] = new[] { "Can't load the catalog right now.", "Не удаётся загрузить каталог.", "تعذّر تحميل الكتالوج الآن.", "No se puede cargar el catálogo ahora.", "Impossible de charger le catalogue pour l'instant.", "Der Katalog kann gerade nicht geladen werden.", "Não foi possível carregar o catálogo agora.", "目前无法加载目录。" };
        if (!tr.ContainsKey("אין עדיין ווידג'טים בקהילה.")) tr["אין עדיין ווידג'טים בקהילה."] = new[] { "No community widgets yet.", "Виджетов сообщества пока нет.", "لا توجد أدوات من المجتمع بعد.", "Aún no hay widgets de la comunidad.", "Aucun widget de la communauté pour l'instant.", "Noch keine Community-Widgets.", "Ainda não há widgets da comunidade.", "还没有社区小组件。" };
        if (!tr.ContainsKey("הווידג'טים בקהילה אינם רשמיים ולא נבדקו על ידי המפתח. ההורדה והשימוש בהם על אחריותך בלבד.")) tr["הווידג'טים בקהילה אינם רשמיים ולא נבדקו על ידי המפתח. ההורדה והשימוש בהם על אחריותך בלבד."] = new[] { "Community widgets are not official and were not checked by the developer. Downloading and using them is at your own risk.", "Виджеты сообщества неофициальные и не проверены разработчиком. Вы скачиваете и используете их на свой риск.", "أدوات المجتمع غير رسمية ولم يفحصها المطوّر. التنزيل والاستخدام على مسؤوليتك وحدك.", "Los widgets de la comunidad no son oficiales ni los revisó el desarrollador. Descargarlos y usarlos es bajo tu propio riesgo.", "Les widgets de la communauté ne sont pas officiels et n'ont pas été vérifiés par le développeur. Vous les téléchargez et les utilisez à vos risques.", "Community-Widgets sind nicht offiziell und wurden vom Entwickler nicht geprüft. Download und Nutzung erfolgen auf eigenes Risiko.", "Os widgets da comunidade não são oficiais e não foram verificados pelo desenvolvedor. Baixar e usar é por sua conta e risco.", "社区小组件不是官方的，也未经开发者检查。下载和使用风险自负。" };
        if (!tr.ContainsKey("הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים.")) tr["הוסף ווידג'טים לשולחן העבודה. הרשמיים נבנו ונבדקו על ידי DeskPods; ווידג'טים מהקהילה נוצרו על ידי משתמשים."] = new[] { "Add widgets to your desktop. Official ones are built and checked by DeskPods; community widgets are made by users.", "Добавляйте виджеты на рабочий стол. Официальные созданы и проверены DeskPods, виджеты сообщества созданы пользователями.", "أضف أدوات إلى سطح المكتب. الرسمية صنعتها DeskPods وفحصتها؛ أدوات المجتمع صنعها المستخدمون.", "Añade widgets al escritorio. Los oficiales los crea y revisa DeskPods; los de la comunidad los crean usuarios.", "Ajoutez des widgets au bureau. Les officiels sont créés et vérifiés par DeskPods ; ceux de la communauté sont créés par des utilisateurs.", "Füge Widgets zum Desktop hinzu. Offizielle werden von DeskPods gebaut und geprüft, Community-Widgets stammen von Nutzern.", "Adicione widgets à área de trabalho. Os oficiais são feitos e verificados pelo DeskPods; os da comunidade são feitos por usuários.", "向桌面添加小组件。官方小组件由 DeskPods 制作并检查；社区小组件由用户制作。" };
        if (!tr.ContainsKey("החבילה לא תקינה ולא ניתן להוסיף אותה.")) tr["החבילה לא תקינה ולא ניתן להוסיף אותה."] = new[] { "This package is invalid and can't be added.", "Пакет повреждён, его нельзя добавить.", "هذه الحزمة غير صالحة ولا يمكن إضافتها.", "El paquete no es válido y no se puede añadir.", "Ce paquet n'est pas valide et ne peut pas être ajouté.", "Das Paket ist ungültig und kann nicht hinzugefügt werden.", "O pacote é inválido e não pode ser adicionado.", "此包无效，无法添加。" };
        if (!tr.ContainsKey("הסר מהמחשב")) tr["הסר מהמחשב"] = new[] { "Remove from this PC", "Удалить с ПК", "إزالة من الجهاز", "Quitar del PC", "Supprimer du PC", "Vom PC entfernen", "Remover do PC", "从电脑中移除" };
        if (!tr.ContainsKey("הקטלוג של הקהילה עוד לא באוויר.")) tr["הקטלוג של הקהילה עוד לא באוויר."] = new[] { "The community catalog isn't online yet.", "Каталог сообщества пока не опубликован.", "كتالوج المجتمع غير متاح بعد.", "El catálogo de la comunidad aún no está en línea.", "Le catalogue de la communauté n'est pas encore en ligne.", "Der Community-Katalog ist noch nicht online.", "O catálogo da comunidade ainda não está no ar.", "社区目录尚未上线。" };
        if (!tr.ContainsKey("ווידג'ט מהקהילה")) tr["ווידג'ט מהקהילה"] = new[] { "Community widget", "Виджет сообщества", "أداة من المجتمع", "Widget de la comunidad", "Widget de la communauté", "Community-Widget", "Widget da comunidade", "社区小组件" };
        if (!tr.ContainsKey("ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח.")) tr["ווידג'ט מהקהילה: לא רשמי ולא נבדק על ידי המפתח."] = new[] { "Community widget: not official and not checked by the developer.", "Виджет сообщества: неофициальный и не проверен разработчиком.", "أداة من المجتمع: غير رسمية ولم يفحصها المطوّر.", "Widget de la comunidad: no oficial y no revisado por el desarrollador.", "Widget de la communauté : non officiel et non vérifié par le développeur.", "Community-Widget: nicht offiziell und nicht vom Entwickler geprüft.", "Widget da comunidade: não oficial e não verificado pelo desenvolvedor.", "社区小组件：非官方，未经开发者检查。" };
        if (!tr.ContainsKey("ווידג'טים מהקהילה")) tr["ווידג'טים מהקהילה"] = new[] { "Community widgets", "Виджеты сообщества", "أدوات المجتمع", "Widgets de la comunidad", "Widgets de la communauté", "Community-Widgets", "Widgets da comunidade", "社区小组件" };
        if (!tr.ContainsKey("ווידג'טים שאנשים מהקהילה יצרו ושיתפו. הם לא רשמיים ולא נבדקים על ידי המפתח.")) tr["ווידג'טים שאנשים מהקהילה יצרו ושיתפו. הם לא רשמיים ולא נבדקים על ידי המפתח."] = new[] { "Widgets made and shared by the community. They are not official and are not checked by the developer.", "Виджеты, созданные сообществом. Они неофициальные и не проверяются разработчиком.", "أدوات صنعها المجتمع وشاركها. إنها غير رسمية ولا يفحصها المطوّر.", "Widgets creados y compartidos por la comunidad. No son oficiales ni los revisa el desarrollador.", "Des widgets créés et partagés par la communauté. Ils ne sont pas officiels et ne sont pas vérifiés par le développeur.", "Von der Community erstellte und geteilte Widgets. Sie sind nicht offiziell und werden vom Entwickler nicht geprüft.", "Widgets criados e compartilhados pela comunidade. Não são oficiais e não são verificados pelo desenvolvedor.", "由社区制作和分享的小组件。非官方，也不经开发者检查。" };
        if (!tr.ContainsKey("חנות ווידג'טים")) tr["חנות ווידג'טים"] = new[] { "Widget store", "Магазин виджетов", "متجر الأدوات", "Tienda de widgets", "Boutique de widgets", "Widget-Store", "Loja de widgets", "小组件商店" };
        if (!tr.ContainsKey("טוען את הקטלוג…")) tr["טוען את הקטלוג…"] = new[] { "Loading the catalog…", "Загрузка каталога…", "جارٍ تحميل الكتالوج…", "Cargando el catálogo…", "Chargement du catalogue…", "Katalog wird geladen…", "Carregando o catálogo…", "正在加载目录…" };
        if (!tr.ContainsKey("טען מחדש")) tr["טען מחדש"] = new[] { "Reload", "Обновить", "إعادة التحميل", "Recargar", "Recharger", "Neu laden", "Recarregar", "重新加载" };
        if (!tr.ContainsKey("כדי לשמור עליך, ווידג'ט מהקהילה לא יכול להריץ קוד ולא יכול לגשת לקבצים או למחשב. הוא רק מציג טקסט ותמונות, ומתחבר לאינטרנט רק לכתובות שהוא מצהיר עליהן.")) tr["כדי לשמור עליך, ווידג'ט מהקהילה לא יכול להריץ קוד ולא יכול לגשת לקבצים או למחשב. הוא רק מציג טקסט ותמונות, ומתחבר לאינטרנט רק לכתובות שהוא מצהיר עליהן."] = new[] { "To keep you safe, a community widget can't run code and can't access your files or PC. It only shows text and images, and connects only to the internet addresses it declares.", "Ради вашей безопасности виджет сообщества не может запускать код и не имеет доступа к файлам и ПК. Он только показывает текст и изображения и подключается лишь к заявленным адресам.", "لحمايتك، لا يمكن لأداة المجتمع تشغيل أي كود أو الوصول إلى ملفاتك أو جهازك. إنها تعرض نصوصًا وصورًا فقط، وتتصل فقط بالعناوين التي تصرّح بها.", "Para protegerte, un widget de la comunidad no puede ejecutar código ni acceder a tus archivos o al PC. Solo muestra texto e imágenes y se conecta solo a las direcciones que declara.", "Pour vous protéger, un widget de la communauté ne peut ni exécuter de code ni accéder à vos fichiers ou au PC. Il affiche seulement du texte et des images et ne se connecte qu'aux adresses qu'il déclare.", "Zu deinem Schutz kann ein Community-Widget keinen Code ausführen und nicht auf Dateien oder den PC zugreifen. Es zeigt nur Text und Bilder und verbindet sich nur mit den angegebenen Adressen.", "Para sua segurança, um widget da comunidade não pode executar código nem acessar seus arquivos ou o PC. Ele só mostra texto e imagens e se conecta apenas aos endereços que declara.", "为保护你的安全，社区小组件不能运行代码，也不能访问你的文件或电脑。它只显示文字和图片，并且只连接它声明的网址。" };
        if (!tr.ContainsKey("כניסה לקהילה")) tr["כניסה לקהילה"] = new[] { "Enter Community", "Перейти в сообщество", "دخول المجتمع", "Entrar en la comunidad", "Entrer dans la communauté", "Community öffnen", "Entrar na comunidade", "进入社区" };
        if (!tr.ContainsKey("כתובת הקטלוג")) tr["כתובת הקטלוג"] = new[] { "Catalog address", "Адрес каталога", "عنوان الكتالوج", "Dirección del catálogo", "Adresse du catalogue", "Katalogadresse", "Endereço do catálogo", "目录地址" };
        if (!tr.ContainsKey("לא מתחבר לאינטרנט")) tr["לא מתחבר לאינטרנט"] = new[] { "Doesn't use the internet", "Не подключается к интернету", "لا يتصل بالإنترنت", "No se conecta a internet", "Ne se connecte pas à Internet", "Nutzt kein Internet", "Não se conecta à internet", "不联网" };
        if (!tr.ContainsKey("לא ניתן להוסיף את הווידג'ט")) tr["לא ניתן להוסיף את הווידג'ט"] = new[] { "Can't add the widget", "Не удалось добавить виджет", "تعذّرت إضافة الأداة", "No se puede añadir el widget", "Impossible d'ajouter le widget", "Widget kann nicht hinzugefügt werden", "Não foi possível adicionar o widget", "无法添加小组件" };
        if (!tr.ContainsKey("לא רשמי ולא נבדק על ידי המפתח. לא מריץ קוד ולא ניגש לקבצים או למחשב.")) tr["לא רשמי ולא נבדק על ידי המפתח. לא מריץ קוד ולא ניגש לקבצים או למחשב."] = new[] { "Not official and not checked by the developer. It runs no code and can't access files or the PC.", "Неофициальный, не проверен разработчиком. Не запускает код и не имеет доступа к файлам и ПК.", "غير رسمية ولم يفحصها المطوّر. لا تشغّل أي كود ولا تصل إلى الملفات أو الجهاز.", "No oficial y no revisado por el desarrollador. No ejecuta código ni accede a archivos o al PC.", "Non officiel et non vérifié par le développeur. N'exécute aucun code et n'accède ni aux fichiers ni au PC.", "Nicht offiziell und nicht vom Entwickler geprüft. Führt keinen Code aus und greift nicht auf Dateien oder den PC zu.", "Não oficial e não verificado pelo desenvolvedor. Não executa código nem acessa arquivos ou o PC.", "非官方，未经开发者检查。不运行代码，也不访问文件或电脑。" };
        if (!tr.ContainsKey("מאיפה נטענת רשימת הווידג'טים של הקהילה.")) tr["מאיפה נטענת רשימת הווידג'טים של הקהילה."] = new[] { "Where the list of community widgets is loaded from.", "Откуда загружается список виджетов сообщества.", "المكان الذي تُحمَّل منه قائمة أدوات المجتمع.", "De dónde se carga la lista de widgets de la comunidad.", "D'où est chargée la liste des widgets de la communauté.", "Von wo die Liste der Community-Widgets geladen wird.", "De onde a lista de widgets da comunidade é carregada.", "社区小组件列表的加载来源。" };
        if (!tr.ContainsKey("מאת {0} · גרסה {1}")) tr["מאת {0} · גרסה {1}"] = new[] { "By {0} · version {1}", "Автор {0} · версия {1}", "بواسطة {0} · الإصدار {1}", "De {0} · versión {1}", "Par {0} · version {1}", "Von {0} · Version {1}", "Por {0} · versão {1}", "作者 {0} · 版本 {1}" };
        if (!tr.ContainsKey("מוחק את הווידג'ט מהמחשב.")) tr["מוחק את הווידג'ט מהמחשב."] = new[] { "Deletes the widget from this PC.", "Удаляет виджет с этого ПК.", "يحذف الأداة من هذا الجهاز.", "Borra el widget de este PC.", "Supprime le widget de ce PC.", "Löscht das Widget von diesem PC.", "Apaga o widget deste PC.", "从这台电脑删除此小组件。" };
        if (!tr.ContainsKey("מתחבר אל: ")) tr["מתחבר אל: "] = new[] { "Connects to: ", "Подключается к: ", "يتصل بـ: ", "Se conecta a: ", "Se connecte à : ", "Verbindet sich mit: ", "Conecta-se a: ", "连接到：" };
        if (!tr.ContainsKey("קהילה")) tr["קהילה"] = new[] { "Community", "Сообщество", "المجتمع", "Comunidad", "Communauté", "Community", "Comunidade", "社区" };
        if (!tr.ContainsKey("רשמי")) tr["רשמי"] = new[] { "Official", "Официальный", "رسمي", "Oficial", "Officiel", "Offiziell", "Oficial", "官方" };
        if (!tr.ContainsKey("רשמיים ומאומתים")) tr["רשמיים ומאומתים"] = new[] { "Official and verified", "Официальные и проверенные", "رسمية وموثّقة", "Oficiales y verificados", "Officiels et vérifiés", "Offiziell und geprüft", "Oficiais e verificados", "官方认证" };
        if (!tr.ContainsKey("רשמיים וקהילה")) tr["רשמיים וקהילה"] = new[] { "Official and community", "Официальные и сообщество", "رسمية ومن المجتمع", "Oficiales y de la comunidad", "Officiels et communauté", "Offiziell und Community", "Oficiais e da comunidade", "官方与社区" };
        if (!tr.ContainsKey("עוד לא הוספת ווידג'טים. אפשר להוסיף אותם מהחנות.")) tr["עוד לא הוספת ווידג'טים. אפשר להוסיף אותם מהחנות."] = new[] { "You haven't added any widgets yet. Add them from the store.", "Вы ещё не добавили виджеты. Добавьте их из магазина.", "لم تضف أي أدوات بعد. أضفها من المتجر.", "Aún no has añadido widgets. Añádelos desde la tienda.", "Vous n'avez encore ajouté aucun widget. Ajoutez-les depuis la boutique.", "Du hast noch keine Widgets hinzugefügt. Füge sie im Store hinzu.", "Você ainda não adicionou widgets. Adicione-os pela loja.", "你还没有添加小组件。可以从商店添加。" };
        if (!tr.ContainsKey("נוסף · כבוי")) tr["נוסף · כבוי"] = new[] { "Added · off", "Добавлен · выключен", "مُضافة · متوقفة", "Añadido · apagado", "Ajouté · désactivé", "Hinzugefügt · aus", "Adicionado · desligado", "已添加 · 已关闭" };
        if (!tr.ContainsKey("מומלצים על ידי המפתח")) tr["מומלצים על ידי המפתח"] = new[] { "Recommended by the developer", "Рекомендует разработчик", "موصى بها من المطوّر", "Recomendados por el desarrollador", "Recommandés par le développeur", "Vom Entwickler empfohlen", "Recomendados pelo desenvolvedor", "开发者推荐" };
        if (!tr.ContainsKey("עוד ווידג'טים רשמיים")) tr["עוד ווידג'טים רשמיים"] = new[] { "More official widgets", "Другие официальные виджеты", "المزيد من الأدوات الرسمية", "Más widgets oficiales", "Autres widgets officiels", "Weitere offizielle Widgets", "Mais widgets oficiais", "更多官方小组件" };
        if (!tr.ContainsKey("גרסה {0}")) tr["גרסה {0}"] = new[] { "Version {0}", "Версия {0}", "الإصدار {0}", "Versión {0}", "Version {0}", "Version {0}", "Versão {0}", "版本 {0}" };
        if (!tr.ContainsKey("הסרטון ייפתח בנגן או בדפדפן")) tr["הסרטון ייפתח בנגן או בדפדפן"] = new[] { "The video opens in your player or browser", "Видео откроется в плеере или браузере", "سيُفتح الفيديو في المشغّل أو المتصفح", "El vídeo se abre en tu reproductor o navegador", "La vidéo s'ouvre dans votre lecteur ou navigateur", "Das Video öffnet sich im Player oder Browser", "O vídeo abre no seu player ou navegador", "视频将在播放器或浏览器中打开" };
        if (!tr.ContainsKey("חזרה לחנות")) tr["חזרה לחנות"] = new[] { "Back to the store", "Назад в магазин", "العودة إلى المتجر", "Volver a la tienda", "Retour à la boutique", "Zurück zum Store", "Voltar à loja", "返回商店" };
        if (!tr.ContainsKey("מאת {0}")) tr["מאת {0}"] = new[] { "By {0}", "Автор: {0}", "بواسطة {0}", "De {0}", "Par {0}", "Von {0}", "Por {0}", "作者：{0}" };
        if (!tr.ContainsKey("עודכן לאחרונה: {0}")) tr["עודכן לאחרונה: {0}"] = new[] { "Last updated: {0}", "Последнее обновление: {0}", "آخر تحديث: {0}", "Última actualización: {0}", "Dernière mise à jour : {0}", "Zuletzt aktualisiert: {0}", "Última atualização: {0}", "最后更新：{0}" };
        if (!tr.ContainsKey("פורסם: {0}")) tr["פורסם: {0}"] = new[] { "Published: {0}", "Опубликовано: {0}", "نُشر: {0}", "Publicado: {0}", "Publié : {0}", "Veröffentlicht: {0}", "Publicado: {0}", "发布于：{0}" };
        if (!tr.ContainsKey("פרטים")) tr["פרטים"] = new[] { "Details", "Подробнее", "التفاصيل", "Detalles", "Détails", "Details", "Detalhes", "详情" };
        if (!tr.ContainsKey("צילומי מסך וסרטונים")) tr["צילומי מסך וסרטונים"] = new[] { "Screenshots and videos", "Скриншоты и видео", "لقطات شاشة وفيديوهات", "Capturas y vídeos", "Captures et vidéos", "Screenshots und Videos", "Capturas de tela e vídeos", "截图和视频" };
        if (!tr.ContainsKey("קהילה · לא נבדק על ידי המפתח")) tr["קהילה · לא נבדק על ידי המפתח"] = new[] { "Community · not checked by the developer", "Сообщество · не проверено разработчиком", "المجتمع · لم يفحصها المطوّر", "Comunidad · no revisado por el desarrollador", "Communauté · non vérifié par le développeur", "Community · nicht vom Entwickler geprüft", "Comunidade · não verificado pelo desenvolvedor", "社区 · 未经开发者检查" };
        if (!tr.ContainsKey("רשמי ומאומת")) tr["רשמי ומאומת"] = new[] { "Official and verified", "Официальный и проверенный", "رسمية وموثّقة", "Oficial y verificado", "Officiel et vérifié", "Offiziell und geprüft", "Oficial e verificado", "官方认证" };
        if (!tr.ContainsKey("תיאור")) tr["תיאור"] = new[] { "Description", "Описание", "الوصف", "Descripción", "Description", "Beschreibung", "Descrição", "描述" };
        if (!tr.ContainsKey("הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods.")) tr["הוסף ווידג'טים לשולחן העבודה. כל הווידג'טים כאן רשמיים, נבנו ונבדקו על ידי DeskPods."] = new[] { "Add widgets to your desktop. Every widget here is official, built and checked by DeskPods.", "Добавляйте виджеты на рабочий стол. Все виджеты здесь официальные, созданы и проверены DeskPods.", "أضف أدوات إلى سطح المكتب. كل الأدوات هنا رسمية، صنعتها DeskPods وفحصتها.", "Añade widgets al escritorio. Todos los widgets aquí son oficiales, creados y revisados por DeskPods.", "Ajoutez des widgets au bureau. Tous les widgets ici sont officiels, créés et vérifiés par DeskPods.", "Füge Widgets zum Desktop hinzu. Alle Widgets hier sind offiziell, von DeskPods gebaut und geprüft.", "Adicione widgets à área de trabalho. Todos os widgets aqui são oficiais, feitos e verificados pelo DeskPods.", "向桌面添加小组件。这里的所有小组件都是官方的，由 DeskPods 制作并检查。" };
        if (!tr.ContainsKey("Esc או לחיצה מחוץ לפתק כדי לסיים. נשמר לבד.")) tr["Esc או לחיצה מחוץ לפתק כדי לסיים. נשמר לבד."] = new[] { "Press Esc or click outside the note to finish. Saved automatically.", "Нажмите Esc или щёлкните вне заметки, чтобы закончить. Сохраняется автоматически.", "اضغط Esc أو انقر خارج الملاحظة للإنهاء. يُحفظ تلقائيًا.", "Pulsa Esc o haz clic fuera de la nota para terminar. Se guarda solo.", "Appuyez sur Échap ou cliquez hors de la note pour terminer. Enregistré automatiquement.", "Esc drücken oder außerhalb der Notiz klicken, um fertig zu werden. Wird automatisch gespeichert.", "Pressione Esc ou clique fora da nota para terminar. Salvo automaticamente.", "按 Esc 或点击便笺外部即可完成。自动保存。" };
        if (!tr.ContainsKey("{0} ווידג'טים · {1} מוצגים")) tr["{0} ווידג'טים · {1} מוצגים"] = new[] { "{0} widgets · {1} shown", "Виджетов: {0} · показано: {1}", "{0} أدوات · {1} معروضة", "{0} widgets · {1} visibles", "{0} widgets · {1} affichés", "{0} Widgets · {1} sichtbar", "{0} widgets · {1} visíveis", "{0} 个小组件 · {1} 个显示中" };
        if (!tr.ContainsKey("{0} פתקים")) tr["{0} פתקים"] = new[] { "{0} notes", "Заметок: {0}", "{0} ملاحظات", "{0} notas", "{0} notes", "{0} Notizen", "{0} notas", "{0} 个便笺" };
        if (!tr.ContainsKey("אין ווידג'טים שמתאימים לסינון הזה.")) tr["אין ווידג'טים שמתאימים לסינון הזה."] = new[] { "No widgets match this filter.", "Нет виджетов, подходящих под этот фильтр.", "لا توجد أدوات تطابق هذا الفلتر.", "Ningún widget coincide con este filtro.", "Aucun widget ne correspond à ce filtre.", "Keine Widgets passen zu diesem Filter.", "Nenhum widget corresponde a este filtro.", "没有符合此筛选的小组件。" };
        if (!tr.ContainsKey("אפשר להוסיף כמה פתקים שרוצים. כל פתק נגרר למקום משלו על שולחן העבודה.")) tr["אפשר להוסיף כמה פתקים שרוצים. כל פתק נגרר למקום משלו על שולחן העבודה."] = new[] { "Add as many notes as you like. Drag each note to its own spot on the desktop.", "Добавляйте сколько угодно заметок. Каждую можно перетащить в своё место на рабочем столе.", "أضف ما تشاء من الملاحظات. اسحب كل ملاحظة إلى مكانها على سطح المكتب.", "Añade tantas notas como quieras. Arrastra cada una a su sitio en el escritorio.", "Ajoutez autant de notes que vous voulez. Faites glisser chacune à sa place sur le bureau.", "Füge so viele Notizen hinzu, wie du willst. Zieh jede an ihren eigenen Platz auf dem Desktop.", "Adicione quantas notas quiser. Arraste cada uma para o seu lugar na área de trabalho.", "想加多少便笺都可以。把每个便笺拖到桌面上的位置。" };
        if (!tr.ContainsKey("אפשר עד {0} פתקים.")) tr["אפשר עד {0} פתקים."] = new[] { "You can have up to {0} notes.", "Можно не больше {0} заметок.", "يمكنك إضافة حتى {0} ملاحظة.", "Puedes tener hasta {0} notas.", "Vous pouvez avoir jusqu'à {0} notes.", "Du kannst bis zu {0} Notizen haben.", "Você pode ter até {0} notas.", "最多可以有 {0} 个便笺。" };
        if (!tr.ContainsKey("הווידג'טים שהוספת. אפשר להדליק ולכבות, לשנות הגדרות או להסיר.")) tr["הווידג'טים שהוספת. אפשר להדליק ולכבות, לשנות הגדרות או להסיר."] = new[] { "The widgets you added. Turn them on or off, change settings, or remove them.", "Добавленные вами виджеты. Включайте и выключайте, меняйте настройки или удаляйте.", "الأدوات التي أضفتها. يمكنك تشغيلها وإيقافها وتغيير الإعدادات أو إزالتها.", "Los widgets que añadiste. Actívalos o desactívalos, cambia ajustes o quítalos.", "Les widgets que vous avez ajoutés. Activez-les, désactivez-les, modifiez leurs réglages ou retirez-les.", "Die Widgets, die du hinzugefügt hast. Ein- und ausschalten, Einstellungen ändern oder entfernen.", "Os widgets que você adicionou. Ligue ou desligue, mude configurações ou remova.", "你添加的小组件。可以开关、更改设置或移除。" };
        if (!tr.ContainsKey("הווידג'טים שלי")) tr["הווידג'טים שלי"] = new[] { "My widgets", "Мои виджеты", "أدواتي", "Mis widgets", "Mes widgets", "Meine Widgets", "Meus widgets", "我的小组件" };
        if (!tr.ContainsKey("הוסף ווידג'טים")) tr["הוסף ווידג'טים"] = new[] { "Add widgets", "Добавить виджеты", "إضافة أدوات", "Añadir widgets", "Ajouter des widgets", "Widgets hinzufügen", "Adicionar widgets", "添加小组件" };
        if (!tr.ContainsKey("הטקסט שבפתק יימחק.")) tr["הטקסט שבפתק יימחק."] = new[] { "The text in the note will be deleted.", "Текст заметки будет удалён.", "سيتم حذف نص الملاحظة.", "Se borrará el texto de la nota.", "Le texte de la note sera supprimé.", "Der Text der Notiz wird gelöscht.", "O texto da nota será apagado.", "便笺中的文字将被删除。" };
        if (!tr.ContainsKey("הצג ווידג'טים מהקהילה")) tr["הצג ווידג'טים מהקהילה"] = new[] { "Show community widgets", "Показать виджеты сообщества", "عرض أدوات المجتمع", "Mostrar widgets de la comunidad", "Afficher les widgets de la communauté", "Community-Widgets anzeigen", "Mostrar widgets da comunidade", "显示社区小组件" };
        if (!tr.ContainsKey("כוכבים ב-GitHub")) tr["כוכבים ב-GitHub"] = new[] { "GitHub stars", "Звёзды на GitHub", "نجوم GitHub", "Estrellas en GitHub", "Étoiles GitHub", "GitHub-Sterne", "Estrelas no GitHub", "GitHub 星标" };
        if (!tr.ContainsKey("כל הווידג'טים")) tr["כל הווידג'טים"] = new[] { "All widgets", "Все виджеты", "كل الأدوات", "Todos los widgets", "Tous les widgets", "Alle Widgets", "Todos os widgets", "全部小组件" };
        if (!tr.ContainsKey("למחוק את הפתק?")) tr["למחוק את הפתק?"] = new[] { "Delete this note?", "Удалить заметку?", "حذف هذه الملاحظة؟", "¿Eliminar esta nota?", "Supprimer cette note ?", "Diese Notiz löschen?", "Apagar esta nota?", "删除此便笺？" };
        if (!tr.ContainsKey("מאומת ונבדק")) tr["מאומת ונבדק"] = new[] { "Verified and checked", "Проверен и одобрен", "موثّق ومفحوص", "Verificado y revisado", "Vérifié et contrôlé", "Verifiziert und geprüft", "Verificado e checado", "已验证并检查" };
        if (!tr.ContainsKey("מאומתים")) tr["מאומתים"] = new[] { "Verified", "Проверенные", "موثّقة", "Verificados", "Vérifiés", "Verifiziert", "Verificados", "已验证" };
        if (!tr.ContainsKey("מאיפה נטענת רשימת הווידג'טים של הקהילה. \"שחזר ברירת מחדל\" מחזיר את הקטלוג הרשמי של הקהילה.")) tr["מאיפה נטענת רשימת הווידג'טים של הקהילה. \"שחזר ברירת מחדל\" מחזיר את הקטלוג הרשמי של הקהילה."] = new[] { "Where the community widget list is loaded from. \"Restore default\" brings back the official community catalog.", "Откуда загружается список виджетов сообщества. «Восстановить по умолчанию» вернёт официальный каталог сообщества.", "المكان الذي تُحمّل منه قائمة أدوات المجتمع. \"استعادة الافتراضي\" يعيد كتالوج المجتمع الرسمي.", "Desde dónde se carga la lista de widgets de la comunidad. \"Restaurar predeterminado\" recupera el catálogo oficial de la comunidad.", "D'où est chargée la liste des widgets de la communauté. « Rétablir par défaut » remet le catalogue officiel de la communauté.", "Woher die Liste der Community-Widgets geladen wird. „Standard wiederherstellen“ holt den offiziellen Community-Katalog zurück.", "De onde a lista de widgets da comunidade é carregada. \"Restaurar padrão\" traz de volta o catálogo oficial da comunidade.", "社区小组件列表的加载地址。“恢复默认”会恢复官方社区目录。" };
        if (!tr.ContainsKey("מומלץ על ידי המפתח")) tr["מומלץ על ידי המפתח"] = new[] { "Recommended by the developer", "Рекомендовано разработчиком", "موصى به من المطوّر", "Recomendado por el desarrollador", "Recommandé par le développeur", "Vom Entwickler empfohlen", "Recomendado pelo desenvolvedor", "开发者推荐" };
        if (!tr.ContainsKey("מחק פתק")) tr["מחק פתק"] = new[] { "Delete note", "Удалить заметку", "حذف الملاحظة", "Eliminar nota", "Supprimer la note", "Notiz löschen", "Apagar nota", "删除便笺" };
        if (!tr.ContainsKey("מיין לפי")) tr["מיין לפי"] = new[] { "Sort by", "Сортировать", "ترتيب حسب", "Ordenar por", "Trier par", "Sortieren nach", "Ordenar por", "排序方式" };
        if (!tr.ContainsKey("נוצר על ידי המפתח")) tr["נוצר על ידי המפתח"] = new[] { "Created by the developer", "Создано разработчиком", "من إنشاء المطوّر", "Creado por el desarrollador", "Créé par le développeur", "Vom Entwickler erstellt", "Criado pelo desenvolvedor", "由开发者创建" };
        if (!tr.ContainsKey("נוצרו על ידי המפתח")) tr["נוצרו על ידי המפתח"] = new[] { "Created by the developer", "Созданные разработчиком", "من إنشاء المطوّر", "Creados por el desarrollador", "Créés par le développeur", "Vom Entwickler erstellt", "Criados pelo desenvolvedor", "由开发者创建" };
        if (!tr.ContainsKey("נשמר לבד תוך כדי כתיבה. אפשר גם ללחוץ פעמיים על פתק בשולחן העבודה ולכתוב בו ישירות.")) tr["נשמר לבד תוך כדי כתיבה. אפשר גם ללחוץ פעמיים על פתק בשולחן העבודה ולכתוב בו ישירות."] = new[] { "Saved as you type. You can also double-click a note on the desktop and write in it directly.", "Сохраняется по мере ввода. Можно также дважды щёлкнуть заметку на рабочем столе и писать прямо в ней.", "يُحفظ أثناء الكتابة. يمكنك أيضًا النقر نقرًا مزدوجًا على ملاحظة في سطح المكتب والكتابة فيها مباشرة.", "Se guarda mientras escribes. También puedes hacer doble clic en una nota del escritorio y escribir en ella.", "Enregistré pendant la saisie. Vous pouvez aussi double-cliquer sur une note du bureau et écrire directement dedans.", "Wird beim Tippen gespeichert. Du kannst auch auf eine Notiz auf dem Desktop doppelklicken und direkt hineinschreiben.", "Salvo enquanto você digita. Você também pode clicar duas vezes numa nota na área de trabalho e escrever nela.", "输入时自动保存。也可以双击桌面上的便笺直接书写。" };
        if (!tr.ContainsKey("סדר אקראי")) tr["סדר אקראי"] = new[] { "Random order", "Случайный порядок", "ترتيب عشوائي", "Orden aleatorio", "Ordre aléatoire", "Zufällige Reihenfolge", "Ordem aleatória", "随机顺序" };
        if (!tr.ContainsKey("עוד לא הוספת ווידג'טים")) tr["עוד לא הוספת ווידג'טים"] = new[] { "No widgets added yet", "Виджеты ещё не добавлены", "لم تُضف أي أدوات بعد", "Aún no has añadido widgets", "Aucun widget ajouté", "Noch keine Widgets hinzugefügt", "Nenhum widget adicionado ainda", "还没有添加小组件" };
        if (!tr.ContainsKey("עודכן {0}")) tr["עודכן {0}"] = new[] { "Updated {0}", "Обновлено {0}", "تم التحديث {0}", "Actualizado {0}", "Mis à jour le {0}", "Aktualisiert {0}", "Atualizado {0}", "更新于 {0}" };
        if (!tr.ContainsKey("עודכן לאחרונה")) tr["עודכן לאחרונה"] = new[] { "Recently updated", "Недавно обновлённые", "المحدّثة مؤخرًا", "Actualizados recientemente", "Mis à jour récemment", "Kürzlich aktualisiert", "Atualizados recentemente", "最近更新" };
        if (!tr.ContainsKey("ערוך פתק")) tr["ערוך פתק"] = new[] { "Edit note", "Изменить заметку", "تعديل الملاحظة", "Editar nota", "Modifier la note", "Notiz bearbeiten", "Editar nota", "编辑便笺" };
        if (!tr.ContainsKey("פתח את החנות")) tr["פתח את החנות"] = new[] { "Open the store", "Открыть магазин", "فتح المتجر", "Abrir la tienda", "Ouvrir la boutique", "Store öffnen", "Abrir a loja", "打开商店" };
        if (!tr.ContainsKey("פתק {0}")) tr["פתק {0}"] = new[] { "Note {0}", "Заметка {0}", "ملاحظة {0}", "Nota {0}", "Note {0}", "Notiz {0}", "Nota {0}", "便笺 {0}" };
        if (!tr.ContainsKey("פתק חדש")) tr["פתק חדש"] = new[] { "New note", "Новая заметка", "ملاحظة جديدة", "Nueva nota", "Nouvelle note", "Neue Notiz", "Nova nota", "新建便笺" };
        if (!tr.ContainsKey("פתקים")) tr["פתקים"] = new[] { "Notes", "Заметки", "ملاحظات", "Notas", "Notes", "Notizen", "Notas", "便笺" };
        if (!tr.ContainsKey("רשמיים")) tr["רשמיים"] = new[] { "Official", "Официальные", "رسمية", "Oficiales", "Officiels", "Offiziell", "Oficiais", "官方" };
        if (!tr.ContainsKey("שחזר ברירת מחדל")) tr["שחזר ברירת מחדל"] = new[] { "Restore default", "Восстановить по умолчанию", "استعادة الافتراضي", "Restaurar predeterminado", "Rétablir par défaut", "Standard wiederherstellen", "Restaurar padrão", "恢复默认" };
        if (!tr.ContainsKey("תצוגת כרטיסים")) tr["תצוגת כרטיסים"] = new[] { "Card view", "Плитки", "عرض البطاقات", "Vista de tarjetas", "Vue en cartes", "Kartenansicht", "Visualização em cartões", "卡片视图" };
        if (!tr.ContainsKey("תצוגת רשימה")) tr["תצוגת רשימה"] = new[] { "List view", "Список", "عرض القائمة", "Vista de lista", "Vue en liste", "Listenansicht", "Visualização em lista", "列表视图" };
        if (!tr.ContainsKey("צבע הפתק")) tr["צבע הפתק"] = new[] { "Note color", "Цвет заметки", "لون الملاحظة", "Color de la nota", "Couleur de la note", "Notizfarbe", "Cor da nota", "便笺颜色" };
        if (!tr.ContainsKey("רגיל")) tr["רגיל"] = new[] { "Default", "Обычный", "افتراضي", "Predeterminado", "Par défaut", "Standard", "Padrão", "默认" };
        if (!tr.ContainsKey("צהוב")) tr["צהוב"] = new[] { "Yellow", "Жёлтый", "أصفر", "Amarillo", "Jaune", "Gelb", "Amarelo", "黄色" };
        if (!tr.ContainsKey("כתום")) tr["כתום"] = new[] { "Orange", "Оранжевый", "برتقالي", "Naranja", "Orange", "Orange", "Laranja", "橙色" };
        if (!tr.ContainsKey("ורוד")) tr["ורוד"] = new[] { "Pink", "Розовый", "وردي", "Rosa", "Rose", "Rosa", "Rosa", "粉色" };
        if (!tr.ContainsKey("סגול")) tr["סגול"] = new[] { "Purple", "Фиолетовый", "بنفسجي", "Morado", "Violet", "Lila", "Roxo", "紫色" };
        if (!tr.ContainsKey("כחול")) tr["כחול"] = new[] { "Blue", "Синий", "أزرق", "Azul", "Bleu", "Blau", "Azul", "蓝色" };
        if (!tr.ContainsKey("ירוק")) tr["ירוק"] = new[] { "Green", "Зелёный", "أخضر", "Verde", "Vert", "Grün", "Verde", "绿色" };
        if (!tr.ContainsKey("אפור")) tr["אפור"] = new[] { "Gray", "Серый", "رمادي", "Gris", "Gris", "Grau", "Cinza", "灰色" };
            if (!tr.ContainsKey("TB")) tr["TB"] = new[] { "TB", "ТБ", "تيرابايت", "TB", "To", "TB", "TB", "TB" };
        if (!tr.ContainsKey("קהילה · נבדק ואומת על ידי המפתח")) tr["קהילה · נבדק ואומת על ידי המפתח"] = new[] { "Community · checked and verified by the developer", "Сообщество · проверено разработчиком", "المجتمع · تم فحصها والتحقق منها من قبل المطور", "Comunidad · revisado y verificado por el desarrollador", "Communauté · vérifié par le développeur", "Community · vom Entwickler geprüft und verifiziert", "Comunidade · verificado pelo desenvolvedor", "社区 · 已由开发者检查并验证" };
        if (!tr.ContainsKey("GB")) tr["GB"] = new[] { "GB", "ГБ", "غيغابايت", "GB", "Go", "GB", "GB", "GB" };
        if (!tr.ContainsKey("כולם")) tr["כולם"] = new[] { "All", "Все", "الكل", "Todos", "Tous", "Alle", "Todos", "全部" };   // the store filter (not "all time")
        if (!tr.ContainsKey("שעונים בעולם")) tr["שעונים בעולם"] = new[] { "World clocks", "Мировое время", "ساعات العالم", "Relojes mundiales", "Horloges mondiales", "Weltuhren", "Relógios mundiais", "世界时钟" };
        if (!tr.ContainsKey("השעה עכשיו בערים שאתה בוחר מכל העולם, בסדר שלך.")) tr["השעה עכשיו בערים שאתה בוחר מכל העולם, בסדר שלך."] = new[] { "The current time in cities you pick from around the world, in your order.", "Текущее время в выбранных вами городах мира, в вашем порядке.", "الوقت الحالي في المدن التي تختارها حول العالم، بالترتيب الذي تريده.", "La hora actual en las ciudades del mundo que elijas, en tu orden.", "L'heure actuelle dans les villes du monde de votre choix, dans votre ordre.", "Die aktuelle Uhrzeit in Städten deiner Wahl weltweit, in deiner Reihenfolge.", "A hora atual nas cidades do mundo que você escolher, na sua ordem.", "按你的顺序显示你选择的世界各地城市的当前时间。" };
        if (!tr.ContainsKey("לא נבחרו ערים. בחר ערים בהגדרות הווידג'ט.")) tr["לא נבחרו ערים. בחר ערים בהגדרות הווידג'ט."] = new[] { "No cities chosen. Pick cities in the widget settings.", "Города не выбраны. Выберите их в настройках виджета.", "لم يتم اختيار مدن. اختر المدن من إعدادات الأداة.", "No hay ciudades elegidas. Elígelas en los ajustes del widget.", "Aucune ville choisie. Choisissez-en dans les réglages du widget.", "Keine Städte gewählt. Wähle Städte in den Widget-Einstellungen.", "Nenhuma cidade escolhida. Escolha nas configurações do widget.", "尚未选择城市。请在小组件设置中选择城市。" };
        if (!tr.ContainsKey("הזז למעלה")) tr["הזז למעלה"] = new[] { "Move up", "Вверх", "تحريك لأعلى", "Subir", "Monter", "Nach oben", "Mover para cima", "上移" };
        if (!tr.ContainsKey("הזז למטה")) tr["הזז למטה"] = new[] { "Move down", "Вниз", "تحريك لأسفل", "Bajar", "Descendre", "Nach unten", "Mover para baixo", "下移" };
        if (!tr.ContainsKey("הסר")) tr["הסר"] = new[] { "Remove", "Убрать", "إزالة", "Quitar", "Retirer", "Entfernen", "Remover", "移除" };
        if (!tr.ContainsKey("נוסף")) tr["נוסף"] = new[] { "Added", "Добавлено", "تمت الإضافة", "Añadida", "Ajoutée", "Hinzugefügt", "Adicionada", "已添加" };
        if (!tr.ContainsKey("הוסף")) tr["הוסף"] = new[] { "Add", "Добавить", "إضافة", "Añadir", "Ajouter", "Hinzufügen", "Adicionar", "添加" };
        if (!tr.ContainsKey("לא נמצאה עיר בשם הזה.")) tr["לא נמצאה עיר בשם הזה."] = new[] { "No city found with that name.", "Город с таким названием не найден.", "لم يتم العثور على مدينة بهذا الاسم.", "No se encontró ninguna ciudad con ese nombre.", "Aucune ville trouvée avec ce nom.", "Keine Stadt mit diesem Namen gefunden.", "Nenhuma cidade encontrada com esse nome.", "找不到该名称的城市。" };
        if (!tr.ContainsKey("הערים שלך")) tr["הערים שלך"] = new[] { "Your cities", "Ваши города", "مدنك", "Tus ciudades", "Vos villes", "Deine Städte", "Suas cidades", "你的城市" };
        if (!tr.ContainsKey("מופיעות בווידג'ט לפי הסדר הזה (עד {0}).")) tr["מופיעות בווידג'ט לפי הסדר הזה (עד {0})."] = new[] { "Shown in the widget in this order (up to {0}).", "Показываются в виджете в этом порядке (до {0}).", "تظهر في الأداة بهذا الترتيب (حتى {0}).", "Se muestran en el widget en este orden (hasta {0}).", "Affichées dans le widget dans cet ordre (jusqu'à {0}).", "Werden im Widget in dieser Reihenfolge gezeigt (bis zu {0}).", "Aparecem no widget nesta ordem (até {0}).", "按此顺序显示在小组件中（最多 {0} 个）。" };
        if (!tr.ContainsKey("הוסף עיר")) tr["הוסף עיר"] = new[] { "Add a city", "Добавить город", "إضافة مدينة", "Añadir ciudad", "Ajouter une ville", "Stadt hinzufügen", "Adicionar cidade", "添加城市" };
        if (!tr.ContainsKey("חפש עיר בכל שפה.")) tr["חפש עיר בכל שפה."] = new[] { "Search for a city in any language.", "Ищите город на любом языке.", "ابحث عن مدينة بأي لغة.", "Busca una ciudad en cualquier idioma.", "Cherchez une ville dans n'importe quelle langue.", "Suche eine Stadt in jeder Sprache.", "Pesquise uma cidade em qualquer idioma.", "用任何语言搜索城市。" };
        if (!tr.ContainsKey("סל המיחזור כבר נמצא בתיקייה הזאת.")) tr["סל המיחזור כבר נמצא בתיקייה הזאת."] = new[] { "The Recycle Bin is already in this folder.", "Корзина уже в этой папке.", "سلة المحذوفات موجودة بالفعل في هذا المجلد.", "La Papelera ya está en esta carpeta.", "La Corbeille est déjà dans ce dossier.", "Der Papierkorb ist bereits in diesem Ordner.", "A Lixeira já está nesta pasta.", "回收站已在此文件夹中。" };
    }
}
