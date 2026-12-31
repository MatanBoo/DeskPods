using System.Collections.Generic;

// Liquid-glass cursor (Glide) strings. Hebrew is the key; en, ru, ar, es, fr, de, pt, zh.
static class GlideLang
{
    public const string Credit = "Liquid-glass cursor: Glide by fr4gout (MIT) — https://github.com/fr4gout/glide";
    public const string Url = "https://github.com/fr4gout/glide";

    public static readonly string[] KeysForTest = {
        "סמן עכבר",
        "סמן זכוכית נוזלית (Glide)",
        "סמן עכבר אופציונלי עם תנועה חלקה. כבוי כברירת מחדל. DeskPods מפעיל ועוצר את Glide בעצמו, בלי הפעלה אוטומטית של Glide ובלי עדכונים של Glide.",
        "חומר",
        "זכוכית של הסמן",
        "מתכת",
        "דיו",
        "חימר",
        "גודל הסמן",
        "כבוי כברירת מחדל. פועל רק כשמודול Glide דלוק.",
        "הפעילו קודם את מודול Glide בהגדרות ← מודולים.",
        Credit
    };

    public static void Add(Dictionary<string, string[]> tr)
    {
        Put(tr, "סמן עכבר", "Mouse cursor", "Курсор мыши", "مؤشر الفأرة", "Cursor del ratón", "Curseur de la souris", "Mauszeiger", "Cursor do mouse", "鼠标指针");
        Put(tr, "סמן זכוכית נוזלית (Glide)",
            "Liquid-glass cursor (Glide)",
            "Курсор из жидкого стекла (Glide)",
            "مؤشر زجاج سائل (Glide)",
            "Cursor de cristal líquido (Glide)",
            "Curseur en verre liquide (Glide)",
            "Flüssigglas-Mauszeiger (Glide)",
            "Cursor de vidro líquido (Glide)",
            "液态玻璃光标 (Glide)");
        Put(tr, "סמן עכבר אופציונלי עם תנועה חלקה. כבוי כברירת מחדל. DeskPods מפעיל ועוצר את Glide בעצמו, בלי הפעלה אוטומטית של Glide ובלי עדכונים של Glide.",
            "An optional mouse cursor with smooth motion. Off by default. DeskPods starts and stops Glide itself, with Glide auto-start and Glide updates left off.",
            "Необязательный курсор с плавным движением. По умолчанию выключен. DeskPods сам запускает и останавливает Glide; автозапуск и обновления Glide выключены.",
            "مؤشر فأرة اختياري بحركة سلسة. متوقف افتراضيًا. يشغّل DeskPods برنامج Glide ويوقفه بنفسه، مع إبقاء التشغيل التلقائي وتحديثات Glide متوقفة.",
            "Un cursor de ratón opcional con movimiento suave. Apagado de forma predeterminada. DeskPods inicia y detiene Glide por sí mismo, con el inicio automático y las actualizaciones de Glide apagados.",
            "Un curseur de souris facultatif au mouvement fluide. Désactivé par défaut. DeskPods démarre et arrête Glide lui-même, sans démarrage automatique ni mises à jour de Glide.",
            "Ein optionaler Mauszeiger mit weicher Bewegung. Standardmäßig aus. DeskPods startet und stoppt Glide selbst; Autostart und Updates von Glide bleiben aus.",
            "Um cursor de mouse opcional com movimento suave. Desligado por padrão. O DeskPods inicia e para o Glide sozinho, com a inicialização automática e as atualizações do Glide desligadas.",
            "可选的流畅鼠标指针。默认关闭。DeskPods 自行启动和停止 Glide，并关闭 Glide 的自动启动和更新。");
        Put(tr, "חומר", "Material", "Материал", "المادة", "Material", "Matière", "Material", "Material", "材质");
        Put(tr, "זכוכית של הסמן", "Glass", "Стекло", "زجاج", "Cristal", "Verre", "Glas", "Vidro", "玻璃");
        Put(tr, "מתכת", "Metal", "Металл", "معدن", "Metal", "Métal", "Metall", "Metal", "金属");
        Put(tr, "דיו", "Ink", "Чернила", "حبر", "Tinta", "Encre", "Tinte", "Tinta", "墨水");
        Put(tr, "חימר", "Clay", "Глина", "صلصال", "Arcilla", "Argile", "Ton", "Argila", "粘土");
        Put(tr, "גודל הסמן", "Cursor size", "Размер курсора", "حجم المؤشر", "Tamaño del cursor", "Taille du curseur", "Zeigergröße", "Tamanho do cursor", "指针大小");
        Put(tr, "כבוי כברירת מחדל. פועל רק כשמודול Glide דלוק.",
            "Off by default. Runs only while the Glide module is on.",
            "По умолчанию выключен. Работает только пока модуль Glide включён.",
            "متوقف افتراضيًا. يعمل فقط عندما تكون وحدة Glide قيد التشغيل.",
            "Apagado de forma predeterminada. Funciona solo mientras el módulo Glide está encendido.",
            "Désactivé par défaut. Fonctionne seulement tant que le module Glide est activé.",
            "Standardmäßig aus. Läuft nur, solange das Glide-Modul eingeschaltet ist.",
            "Desligado por padrão. Funciona só enquanto o módulo Glide estiver ligado.",
            "默认关闭。仅在 Glide 模块开启时运行。");
        Put(tr, "הפעילו קודם את מודול Glide בהגדרות ← מודולים.",
            "Turn the Glide module on first in Settings → Modules.",
            "Сначала включите модуль Glide в Настройки → Модули.",
            "شغّل وحدة Glide أولًا من الإعدادات ← الوحدات.",
            "Primero enciende el módulo Glide en Ajustes → Módulos.",
            "Activez d'abord le module Glide dans Réglages → Modules.",
            "Schalten Sie zuerst das Glide-Modul unter Einstellungen → Module ein.",
            "Ligue primeiro o módulo Glide em Configurações → Módulos.",
            "请先在 设置 → 模块 中打开 Glide 模块。");
        Put(tr, Credit,
            Credit,
            "Курсор из жидкого стекла: Glide от fr4gout (MIT) — https://github.com/fr4gout/glide",
            "مؤشر زجاج سائل: Glide من fr4gout (MIT) — https://github.com/fr4gout/glide",
            "Cursor de cristal líquido: Glide de fr4gout (MIT) — https://github.com/fr4gout/glide",
            "Curseur en verre liquide : Glide par fr4gout (MIT) — https://github.com/fr4gout/glide",
            "Flüssigglas-Mauszeiger: Glide von fr4gout (MIT) — https://github.com/fr4gout/glide",
            "Cursor de vidro líquido: Glide de fr4gout (MIT) — https://github.com/fr4gout/glide",
            "液态玻璃光标：Glide，作者 fr4gout（MIT）— https://github.com/fr4gout/glide");
        Put(tr, "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide", "Glide");
    }

    static void Put(Dictionary<string, string[]> tr, string he, string en, string ru, string ar, string es, string fr, string de, string pt, string zh)
    {
        if (!tr.ContainsKey(he)) tr[he] = new[] { en, ru, ar, es, fr, de, pt, zh };
    }
}
