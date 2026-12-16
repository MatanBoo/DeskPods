using System.Collections.Generic;

// v0.14.0 calendar holidays + my days: the texts in all 9 languages (Hebrew is the key; en, ru, ar, es, fr, de, pt, zh). Keys that already exist keep their translation.
static class HolidayLang
{
    public static readonly string[] KeysForTest = {
        "ראש השנה",
        "יום כיפור",
        "סוכות",
        "שמחת תורה",
        "חנוכה",
        "ט״ו בשבט",
        "פורים",
        "פסח",
        "יום השואה",
        "יום הזיכרון",
        "יום העצמאות",
        "ל״ג בעומר",
        "יום ירושלים",
        "שבועות",
        "תשעה באב",
        "חג ההתגלות",
        "חג המולד האורתודוקסי",
        "יום רביעי של האפר",
        "יום ראשון של הדקלים",
        "יום שישי הטוב",
        "פסחא",
        "פסחא האורתודוקסית",
        "חג העלייה",
        "חג השבועות הנוצרי (פנטקוסט)",
        "יום כל הקדושים",
        "ערב חג המולד",
        "חג המולד",
        "ראש השנה ההג'רית",
        "עשוראא",
        "מולד הנביא",
        "אל-אסראא ואל-מעראג'",
        "תחילת הרמדאן",
        "לילת אל-קדר",
        "עיד אל-פיטר",
        "יום ערפה",
        "עיד אל-אדחא",
        "ראש השנה האזרחית",
        "יום האהבה (ולנטיין)",
        "יום האישה הבין־לאומי",
        "יום הפאי (π)",
        "יום פטריק הקדוש",
        "אחד באפריל",
        "יום כדור הארץ",
        "יום האם",
        "יום הילד הבין־לאומי",
        "יום איכות הסביבה העולמי",
        "יום האב",
        "יום השוקולד העולמי",
        "יום החברות הבין־לאומי",
        "יום הבירה הבין־לאומי",
        "יום השלום הבין־לאומי",
        "יום הקפה הבין־לאומי",
        "האלווין",
        "ערב השנה החדשה (סילבסטר)",
        "חגים ומועדים",
        "בחר אילו חגים וימים מיוחדים יופיעו בלוח השנה.",
        "יהדות",
        "נצרות",
        "אסלאם",
        "ימים בין־לאומיים",
        "הימים שלי",
        "בחר מה להציג",
        "לחץ על חג כדי להסתיר אותו או להציג אותו שוב.",
        "תאריכי החגים המוסלמיים מחושבים מראש ועשויים להשתנות ביום אחד לפי ראיית הירח.",
        "ימי הולדת, ימי נישואין וכל יום שחשוב לך. הם מופיעים בלוח השנה יחד עם החגים.",
        "עדיין לא הוספת ימים.",
        "שם היום",
        "יום",
        "חודש",
        "שנה",
        "חוזר כל שנה",
        "כל שנה",
        "הוסף יום",
        "שמור שינויים",
        "בטל עריכה",
        "ערוך",
        "כתוב שם ותאריך תקין.",
        "+{0} נוספים",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey("ראש השנה")) tr["ראש השנה"] = new[] { "Rosh Hashanah", "Рош ха-Шана", "رأس السنة العبرية", "Rosh Hashaná", "Roch Hachana", "Rosch Haschana", "Rosh Hashaná", "犹太新年" };
        if (!tr.ContainsKey("יום כיפור")) tr["יום כיפור"] = new[] { "Yom Kippur", "Йом-Кипур", "يوم الغفران", "Yom Kipur", "Yom Kippour", "Jom Kippur", "Yom Kipur", "赎罪日" };
        if (!tr.ContainsKey("סוכות")) tr["סוכות"] = new[] { "Sukkot", "Суккот", "عيد العُرُش", "Sucot", "Souccot", "Sukkot", "Sucot", "住棚节" };
        if (!tr.ContainsKey("שמחת תורה")) tr["שמחת תורה"] = new[] { "Simchat Torah", "Симхат Тора", "فرحة التوراة", "Simjá Torá", "Sim'hat Torah", "Simchat Tora", "Simchat Torá", "西赫托拉节" };
        if (!tr.ContainsKey("חנוכה")) tr["חנוכה"] = new[] { "Hanukkah", "Ханука", "عيد الأنوار (حانوكا)", "Janucá", "Hanoukka", "Chanukka", "Chanucá", "光明节" };
        if (!tr.ContainsKey("ט״ו בשבט")) tr["ט״ו בשבט"] = new[] { "Tu BiShvat", "Ту би-Шват", "عيد الشجرة (طو بشفاط)", "Tu BiShvat", "Tou Bichvat", "Tu Bischwat", "Tu BiShvat", "树木新年" };
        if (!tr.ContainsKey("פורים")) tr["פורים"] = new[] { "Purim", "Пурим", "عيد المساخر (بوريم)", "Purim", "Pourim", "Purim", "Purim", "普珥节" };
        if (!tr.ContainsKey("פסח")) tr["פסח"] = new[] { "Passover", "Песах", "عيد الفصح اليهودي", "Pésaj", "Pessa'h", "Pessach", "Pessach", "逾越节" };
        if (!tr.ContainsKey("יום השואה")) tr["יום השואה"] = new[] { "Holocaust Remembrance Day", "День памяти жертв Катастрофы", "يوم ذكرى المحرقة", "Día del Recuerdo del Holocausto", "Jour du souvenir de la Shoah", "Holocaust-Gedenktag", "Dia da Lembrança do Holocausto", "大屠杀纪念日" };
        if (!tr.ContainsKey("יום הזיכרון")) tr["יום הזיכרון"] = new[] { "Israel Memorial Day", "День памяти павших (Израиль)", "يوم الذكرى في إسرائيل", "Día del Recuerdo de Israel", "Jour du souvenir en Israël", "Gedenktag in Israel", "Dia da Memória de Israel", "以色列阵亡将士纪念日" };
        if (!tr.ContainsKey("יום העצמאות")) tr["יום העצמאות"] = new[] { "Israel Independence Day", "День независимости Израиля", "يوم استقلال إسرائيل", "Día de la Independencia de Israel", "Fête de l'indépendance d'Israël", "Unabhängigkeitstag Israels", "Dia da Independência de Israel", "以色列独立日" };
        if (!tr.ContainsKey("ל״ג בעומר")) tr["ל״ג בעומר"] = new[] { "Lag BaOmer", "Лаг ба-Омер", "لاغ بعومر", "Lag BaOmer", "Lag Baomer", "Lag BaOmer", "Lag BaOmer", "篝火节" };
        if (!tr.ContainsKey("יום ירושלים")) tr["יום ירושלים"] = new[] { "Jerusalem Day", "День Иерусалима", "يوم القدس (إسرائيل)", "Día de Jerusalén", "Jour de Jérusalem", "Jerusalemtag", "Dia de Jerusalém", "耶路撒冷日" };
        if (!tr.ContainsKey("שבועות")) tr["שבועות"] = new[] { "Shavuot", "Шавуот", "عيد الأسابيع (شفوعوت)", "Shavuot", "Chavouot", "Schawuot", "Shavuot", "七七节" };
        if (!tr.ContainsKey("תשעה באב")) tr["תשעה באב"] = new[] { "Tisha B'Av", "Девятое ава", "التاسع من آب العبري", "Tishá BeAv", "Ticha Beav", "Tischa beAw", "Tishá BeAv", "圣殿被毁日" };
        if (!tr.ContainsKey("חג ההתגלות")) tr["חג ההתגלות"] = new[] { "Epiphany", "Крещение (Богоявление)", "عيد الغطاس", "Epifanía", "Épiphanie", "Heilige Drei Könige", "Dia de Reis", "主显节" };
        if (!tr.ContainsKey("חג המולד האורתודוקסי")) tr["חג המולד האורתודוקסי"] = new[] { "Orthodox Christmas", "Православное Рождество", "عيد الميلاد الأرثوذكسي", "Navidad ortodoxa", "Noël orthodoxe", "Orthodoxes Weihnachten", "Natal ortodoxo", "东正教圣诞节" };
        if (!tr.ContainsKey("יום רביעי של האפר")) tr["יום רביעי של האפר"] = new[] { "Ash Wednesday", "Пепельная среда", "أربعاء الرماد", "Miércoles de Ceniza", "Mercredi des Cendres", "Aschermittwoch", "Quarta-feira de Cinzas", "圣灰星期三" };
        if (!tr.ContainsKey("יום ראשון של הדקלים")) tr["יום ראשון של הדקלים"] = new[] { "Palm Sunday", "Вербное воскресенье", "أحد الشعانين", "Domingo de Ramos", "Dimanche des Rameaux", "Palmsonntag", "Domingo de Ramos", "圣枝主日" };
        if (!tr.ContainsKey("יום שישי הטוב")) tr["יום שישי הטוב"] = new[] { "Good Friday", "Страстная пятница", "الجمعة العظيمة", "Viernes Santo", "Vendredi saint", "Karfreitag", "Sexta-feira Santa", "耶稣受难日" };
        if (!tr.ContainsKey("פסחא")) tr["פסחא"] = new[] { "Easter", "Пасха (западная)", "عيد الفصح", "Pascua", "Pâques", "Ostern", "Páscoa", "复活节" };
        if (!tr.ContainsKey("פסחא האורתודוקסית")) tr["פסחא האורתודוקסית"] = new[] { "Orthodox Easter", "Православная Пасха", "عيد الفصح الأرثوذكسي", "Pascua ortodoxa", "Pâques orthodoxe", "Orthodoxes Ostern", "Páscoa ortodoxa", "东正教复活节" };
        if (!tr.ContainsKey("חג העלייה")) tr["חג העלייה"] = new[] { "Ascension Day", "Вознесение", "عيد الصعود", "Día de la Ascensión", "Ascension", "Christi Himmelfahrt", "Dia da Ascensão", "耶稣升天节" };
        if (!tr.ContainsKey("חג השבועות הנוצרי (פנטקוסט)")) tr["חג השבועות הנוצרי (פנטקוסט)"] = new[] { "Pentecost", "Пятидесятница", "عيد العنصرة", "Pentecostés", "Pentecôte", "Pfingsten", "Pentecostes", "五旬节" };
        if (!tr.ContainsKey("יום כל הקדושים")) tr["יום כל הקדושים"] = new[] { "All Saints' Day", "День всех святых", "عيد جميع القديسين", "Día de Todos los Santos", "Toussaint", "Allerheiligen", "Dia de Todos os Santos", "诸圣节" };
        if (!tr.ContainsKey("ערב חג המולד")) tr["ערב חג המולד"] = new[] { "Christmas Eve", "Сочельник (западный)", "ليلة عيد الميلاد", "Nochebuena", "Réveillon de Noël", "Heiligabend", "Véspera de Natal", "平安夜" };
        if (!tr.ContainsKey("חג המולד")) tr["חג המולד"] = new[] { "Christmas", "Рождество (западное)", "عيد الميلاد", "Navidad", "Noël", "Weihnachten", "Natal", "圣诞节" };
        if (!tr.ContainsKey("ראש השנה ההג'רית")) tr["ראש השנה ההג'רית"] = new[] { "Islamic New Year", "Исламский Новый год", "رأس السنة الهجرية", "Año Nuevo islámico", "Nouvel An islamique", "Islamisches Neujahr", "Ano Novo islâmico", "伊斯兰新年" };
        if (!tr.ContainsKey("עשוראא")) tr["עשוראא"] = new[] { "Ashura", "Ашура", "عاشوراء", "Ashura", "Achoura", "Aschura", "Ashura", "阿舒拉节" };
        if (!tr.ContainsKey("מולד הנביא")) tr["מולד הנביא"] = new[] { "Mawlid (Prophet's Birthday)", "Мавлид (день рождения Пророка)", "المولد النبوي", "Mawlid (nacimiento del Profeta)", "Mawlid (naissance du Prophète)", "Maulid (Geburtstag des Propheten)", "Mawlid (nascimento do Profeta)", "圣纪节" };
        if (!tr.ContainsKey("אל-אסראא ואל-מעראג'")) tr["אל-אסראא ואל-מעראג'"] = new[] { "Isra and Mi'raj", "Исра и Мирадж", "الإسراء والمعراج", "Isra y Miraj", "Isra et Miraj", "Isra und Mi'radsch", "Isra e Miraj", "登霄节" };
        if (!tr.ContainsKey("תחילת הרמדאן")) tr["תחילת הרמדאן"] = new[] { "Start of Ramadan", "Начало Рамадана", "بداية رمضان", "Comienzo del Ramadán", "Début du ramadan", "Beginn des Ramadan", "Início do Ramadã", "斋月开始" };
        if (!tr.ContainsKey("לילת אל-קדר")) tr["לילת אל-קדר"] = new[] { "Laylat al-Qadr", "Ляйлят аль-Кадр", "ليلة القدر", "Laylat al-Qadr", "Laylat al-Qadr", "Laylat al-Qadr", "Laylat al-Qadr", "盖德尔夜" };
        if (!tr.ContainsKey("עיד אל-פיטר")) tr["עיד אל-פיטר"] = new[] { "Eid al-Fitr", "Ураза-байрам", "عيد الفطر", "Eid al-Fitr", "Aïd el-Fitr", "Zuckerfest (Eid al-Fitr)", "Eid al-Fitr", "开斋节" };
        if (!tr.ContainsKey("יום ערפה")) tr["יום ערפה"] = new[] { "Day of Arafah", "День Арафат", "يوم عرفة", "Día de Arafat", "Jour d'Arafat", "Tag von Arafat", "Dia de Arafat", "阿拉法特日" };
        if (!tr.ContainsKey("עיד אל-אדחא")) tr["עיד אל-אדחא"] = new[] { "Eid al-Adha", "Курбан-байрам", "عيد الأضحى", "Eid al-Adha", "Aïd al-Adha", "Opferfest (Eid al-Adha)", "Eid al-Adha", "宰牲节" };
        if (!tr.ContainsKey("ראש השנה האזרחית")) tr["ראש השנה האזרחית"] = new[] { "New Year's Day", "Новый год", "رأس السنة الميلادية", "Año Nuevo", "Jour de l'An", "Neujahr", "Ano Novo", "元旦" };
        if (!tr.ContainsKey("יום האהבה (ולנטיין)")) tr["יום האהבה (ולנטיין)"] = new[] { "Valentine's Day", "День святого Валентина", "عيد الحب", "San Valentín", "Saint-Valentin", "Valentinstag", "Dia dos Namorados (Valentim)", "情人节" };
        if (!tr.ContainsKey("יום האישה הבין־לאומי")) tr["יום האישה הבין־לאומי"] = new[] { "International Women's Day", "Международный женский день", "اليوم العالمي للمرأة", "Día Internacional de la Mujer", "Journée internationale des femmes", "Internationaler Frauentag", "Dia Internacional da Mulher", "国际妇女节" };
        if (!tr.ContainsKey("יום הפאי (π)")) tr["יום הפאי (π)"] = new[] { "Pi Day (π)", "День числа пи (π)", "يوم باي (π)", "Día de Pi (π)", "Journée de Pi (π)", "Pi-Tag (π)", "Dia do Pi (π)", "圆周率日 (π)" };
        if (!tr.ContainsKey("יום פטריק הקדוש")) tr["יום פטריק הקדוש"] = new[] { "St. Patrick's Day", "День святого Патрика", "عيد القديس باتريك", "Día de San Patricio", "Saint-Patrick", "St. Patrick's Day", "Dia de São Patrício", "圣帕特里克节" };
        if (!tr.ContainsKey("אחד באפריל")) tr["אחד באפריל"] = new[] { "April Fools' Day", "День смеха", "كذبة أبريل", "Día de las Bromas de Abril", "Poisson d'avril", "Aprilscherz-Tag", "Dia da Mentira", "愚人节" };
        if (!tr.ContainsKey("יום כדור הארץ")) tr["יום כדור הארץ"] = new[] { "Earth Day", "День Земли", "يوم الأرض", "Día de la Tierra", "Jour de la Terre", "Tag der Erde", "Dia da Terra", "世界地球日" };
        if (!tr.ContainsKey("יום האם")) tr["יום האם"] = new[] { "Mother's Day", "День матери", "عيد الأم", "Día de la Madre", "Fête des mères", "Muttertag", "Dia das Mães", "母亲节" };
        if (!tr.ContainsKey("יום הילד הבין־לאומי")) tr["יום הילד הבין־לאומי"] = new[] { "International Children's Day", "Международный день защиты детей", "اليوم العالمي للطفل", "Día Internacional del Niño", "Journée internationale des enfants", "Internationaler Kindertag", "Dia Internacional da Criança", "国际儿童节" };
        if (!tr.ContainsKey("יום איכות הסביבה העולמי")) tr["יום איכות הסביבה העולמי"] = new[] { "World Environment Day", "Всемирный день окружающей среды", "اليوم العالمي للبيئة", "Día Mundial del Medio Ambiente", "Journée mondiale de l'environnement", "Weltumwelttag", "Dia Mundial do Meio Ambiente", "世界环境日" };
        if (!tr.ContainsKey("יום האב")) tr["יום האב"] = new[] { "Father's Day", "День отца", "عيد الأب", "Día del Padre", "Fête des pères", "Vatertag", "Dia dos Pais", "父亲节" };
        if (!tr.ContainsKey("יום השוקולד העולמי")) tr["יום השוקולד העולמי"] = new[] { "World Chocolate Day", "Всемирный день шоколада", "اليوم العالمي للشوكولاتة", "Día Mundial del Chocolate", "Journée mondiale du chocolat", "Welttag der Schokolade", "Dia Mundial do Chocolate", "世界巧克力日" };
        if (!tr.ContainsKey("יום החברות הבין־לאומי")) tr["יום החברות הבין־לאומי"] = new[] { "International Friendship Day", "Международный день дружбы", "اليوم الدولي للصداقة", "Día Internacional de la Amistad", "Journée internationale de l'amitié", "Internationaler Tag der Freundschaft", "Dia Internacional da Amizade", "国际友谊日" };
        if (!tr.ContainsKey("יום הבירה הבין־לאומי")) tr["יום הבירה הבין־לאומי"] = new[] { "International Beer Day", "Международный день пива", "اليوم العالمي للبيرة", "Día Internacional de la Cerveza", "Journée internationale de la bière", "Internationaler Tag des Bieres", "Dia Internacional da Cerveja", "国际啤酒日" };
        if (!tr.ContainsKey("יום השלום הבין־לאומי")) tr["יום השלום הבין־לאומי"] = new[] { "International Day of Peace", "Международный день мира", "اليوم الدولي للسلام", "Día Internacional de la Paz", "Journée internationale de la paix", "Internationaler Tag des Friedens", "Dia Internacional da Paz", "国际和平日" };
        if (!tr.ContainsKey("יום הקפה הבין־לאומי")) tr["יום הקפה הבין־לאומי"] = new[] { "International Coffee Day", "Международный день кофе", "اليوم العالمي للقهوة", "Día Internacional del Café", "Journée internationale du café", "Internationaler Tag des Kaffees", "Dia Internacional do Café", "国际咖啡日" };
        if (!tr.ContainsKey("האלווין")) tr["האלווין"] = new[] { "Halloween", "Хэллоуин", "الهالوين", "Halloween", "Halloween", "Halloween", "Halloween", "万圣节前夜" };
        if (!tr.ContainsKey("ערב השנה החדשה (סילבסטר)")) tr["ערב השנה החדשה (סילבסטר)"] = new[] { "New Year's Eve", "Канун Нового года", "ليلة رأس السنة", "Nochevieja", "Saint-Sylvestre", "Silvester", "Véspera de Ano Novo", "新年前夜" };
        if (!tr.ContainsKey("חגים ומועדים")) tr["חגים ומועדים"] = new[] { "Holidays and special days", "Праздники и особые дни", "الأعياد والمناسبات", "Festividades y días especiales", "Fêtes et jours spéciaux", "Feiertage und besondere Tage", "Feriados e dias especiais", "节日和特别日子" };
        if (!tr.ContainsKey("בחר אילו חגים וימים מיוחדים יופיעו בלוח השנה.")) tr["בחר אילו חגים וימים מיוחדים יופיעו בלוח השנה."] = new[] { "Choose which holidays and special days appear on the calendar.", "Выберите, какие праздники и особые дни показывать в календаре.", "اختر الأعياد والأيام الخاصة التي تظهر في التقويم.", "Elige qué festividades y días especiales aparecen en el calendario.", "Choisissez les fêtes et jours spéciaux affichés dans le calendrier.", "Wähle, welche Feiertage und besonderen Tage im Kalender erscheinen.", "Escolha quais feriados e dias especiais aparecem no calendário.", "选择日历中显示哪些节日和特别日子。" };
        if (!tr.ContainsKey("יהדות")) tr["יהדות"] = new[] { "Judaism", "Иудаизм", "اليهودية", "Judaísmo", "Judaïsme", "Judentum", "Judaísmo", "犹太教" };
        if (!tr.ContainsKey("נצרות")) tr["נצרות"] = new[] { "Christianity", "Христианство", "المسيحية", "Cristianismo", "Christianisme", "Christentum", "Cristianismo", "基督教" };
        if (!tr.ContainsKey("אסלאם")) tr["אסלאם"] = new[] { "Islam", "Ислам", "الإسلام", "Islam", "Islam", "Islam", "Islã", "伊斯兰教" };
        if (!tr.ContainsKey("ימים בין־לאומיים")) tr["ימים בין־לאומיים"] = new[] { "International days", "Международные дни", "أيام دولية", "Días internacionales", "Journées internationales", "Internationale Tage", "Dias internacionais", "国际纪念日" };
        if (!tr.ContainsKey("הימים שלי")) tr["הימים שלי"] = new[] { "My days", "Мои дни", "أيامي", "Mis días", "Mes jours", "Meine Tage", "Meus dias", "我的日子" };
        if (!tr.ContainsKey("בחר מה להציג")) tr["בחר מה להציג"] = new[] { "Choose what to show", "Выберите, что показывать", "اختر ما يُعرض", "Elige qué mostrar", "Choisissez quoi afficher", "Wähle, was angezeigt wird", "Escolha o que mostrar", "选择显示内容" };
        if (!tr.ContainsKey("לחץ על חג כדי להסתיר אותו או להציג אותו שוב.")) tr["לחץ על חג כדי להסתיר אותו או להציג אותו שוב."] = new[] { "Click a holiday to hide it or show it again.", "Нажмите на праздник, чтобы скрыть его или снова показать.", "انقر على مناسبة لإخفائها أو لإظهارها مجددًا.", "Haz clic en una festividad para ocultarla o volver a mostrarla.", "Cliquez sur une fête pour la masquer ou l'afficher à nouveau.", "Klicke auf einen Feiertag, um ihn aus- oder wieder einzublenden.", "Clique em um feriado para ocultá-lo ou mostrá-lo novamente.", "点击某个节日即可隐藏或重新显示。" };
        if (!tr.ContainsKey("תאריכי החגים המוסלמיים מחושבים מראש ועשויים להשתנות ביום אחד לפי ראיית הירח.")) tr["תאריכי החגים המוסלמיים מחושבים מראש ועשויים להשתנות ביום אחד לפי ראיית הירח."] = new[] { "Islamic holiday dates are calculated in advance and may shift by a day depending on the moon sighting.", "Даты исламских праздников рассчитаны заранее и могут сдвинуться на день в зависимости от наблюдения луны.", "تُحسب مواعيد الأعياد الإسلامية مسبقًا وقد تتغير بيوم واحد حسب رؤية الهلال.", "Las fechas de las festividades islámicas se calculan de antemano y pueden variar un día según el avistamiento de la luna.", "Les dates des fêtes islamiques sont calculées à l'avance et peuvent varier d'un jour selon l'observation de la lune.", "Islamische Feiertage werden vorab berechnet und können sich je nach Mondsichtung um einen Tag verschieben.", "As datas dos feriados islâmicos são calculadas com antecedência e podem mudar um dia conforme a observação da lua.", "伊斯兰节日日期为预先计算，可能因新月观测而相差一天。" };
        if (!tr.ContainsKey("ימי הולדת, ימי נישואין וכל יום שחשוב לך. הם מופיעים בלוח השנה יחד עם החגים.")) tr["ימי הולדת, ימי נישואין וכל יום שחשוב לך. הם מופיעים בלוח השנה יחד עם החגים."] = new[] { "Birthdays, anniversaries and any day that matters to you. They show on the calendar together with the holidays.", "Дни рождения, годовщины и любые важные для вас дни. Они показываются в календаре вместе с праздниками.", "أعياد الميلاد والذكريات السنوية وأي يوم يهمك. تظهر في التقويم مع الأعياد.", "Cumpleaños, aniversarios y cualquier día que te importe. Aparecen en el calendario junto con las festividades.", "Anniversaires, fêtes de mariage et tout jour qui compte pour vous. Ils s'affichent dans le calendrier avec les fêtes.", "Geburtstage, Jahrestage und jeder Tag, der dir wichtig ist. Sie erscheinen im Kalender zusammen mit den Feiertagen.", "Aniversários, datas comemorativas e qualquer dia importante para você. Eles aparecem no calendário junto com os feriados.", "生日、纪念日以及任何对你重要的日子，会和节日一起显示在日历上。" };
        if (!tr.ContainsKey("עדיין לא הוספת ימים.")) tr["עדיין לא הוספת ימים."] = new[] { "You haven't added any days yet.", "Вы ещё не добавили ни одного дня.", "لم تُضف أي أيام بعد.", "Aún no has añadido ningún día.", "Vous n'avez encore ajouté aucun jour.", "Du hast noch keine Tage hinzugefügt.", "Você ainda não adicionou nenhum dia.", "你还没有添加任何日子。" };
        if (!tr.ContainsKey("שם היום")) tr["שם היום"] = new[] { "Name of the day", "Название дня", "اسم اليوم", "Nombre del día", "Nom du jour", "Name des Tages", "Nome do dia", "日子名称" };
        if (!tr.ContainsKey("יום")) tr["יום"] = new[] { "Day", "День", "اليوم", "Día", "Jour", "Tag", "Dia", "日" };
        if (!tr.ContainsKey("חודש")) tr["חודש"] = new[] { "Month", "Месяц", "الشهر", "Mes", "Mois", "Monat", "Mês", "月" };
        if (!tr.ContainsKey("שנה")) tr["שנה"] = new[] { "Year", "Год", "السنة", "Año", "Année", "Jahr", "Ano", "年" };
        if (!tr.ContainsKey("חוזר כל שנה")) tr["חוזר כל שנה"] = new[] { "Repeats every year", "Повторяется каждый год", "يتكرر كل سنة", "Se repite cada año", "Se répète chaque année", "Wiederholt sich jedes Jahr", "Repete todo ano", "每年重复" };
        if (!tr.ContainsKey("כל שנה")) tr["כל שנה"] = new[] { "Every year", "Каждый год", "كل سنة", "Cada año", "Chaque année", "Jedes Jahr", "Todo ano", "每年" };
        if (!tr.ContainsKey("הוסף יום")) tr["הוסף יום"] = new[] { "Add day", "Добавить день", "إضافة يوم", "Añadir día", "Ajouter un jour", "Tag hinzufügen", "Adicionar dia", "添加日子" };
        if (!tr.ContainsKey("שמור שינויים")) tr["שמור שינויים"] = new[] { "Save changes", "Сохранить изменения", "حفظ التغييرات", "Guardar cambios", "Enregistrer les modifications", "Änderungen speichern", "Salvar alterações", "保存更改" };
        if (!tr.ContainsKey("בטל עריכה")) tr["בטל עריכה"] = new[] { "Cancel editing", "Отменить редактирование", "إلغاء التعديل", "Cancelar edición", "Annuler la modification", "Bearbeiten abbrechen", "Cancelar edição", "取消编辑" };
        if (!tr.ContainsKey("ערוך")) tr["ערוך"] = new[] { "Edit", "Изменить", "تعديل", "Editar", "Modifier", "Bearbeiten", "Editar", "编辑" };
        if (!tr.ContainsKey("כתוב שם ותאריך תקין.")) tr["כתוב שם ותאריך תקין."] = new[] { "Type a name and a valid date.", "Введите название и правильную дату.", "اكتب اسمًا وتاريخًا صحيحًا.", "Escribe un nombre y una fecha válida.", "Saisissez un nom et une date valide.", "Gib einen Namen und ein gültiges Datum ein.", "Digite um nome e uma data válida.", "请输入名称和有效日期。" };
        if (!tr.ContainsKey("+{0} נוספים")) tr["+{0} נוספים"] = new[] { "+{0} more", "ещё {0}", "+{0} أخرى", "+{0} más", "+{0} autres", "+{0} weitere", "+{0} mais", "另外 {0} 个" };
    }
}
