using System.Collections.Generic;

// v0.13.8 camera + microphone widget: the texts in all 9 languages (Hebrew is the key; en, ru, ar, es, fr, de, pt, zh). Keys that already exist keep their translation.
static class CamMicLang
{
    public static readonly string[] KeysForTest = {
        "מצלמה ומיקרופון",
        "השתק את המיקרופון בלחיצה, וראה אם המצלמה או המיקרופון בשימוש עכשיו, ובאיזו אפליקציה.",
        "המיקרופון פועל",
        "המיקרופון מושתק",
        "לא נמצא מיקרופון",
        "לחץ כדי להשתיק",
        "לחץ כדי לבטל השתקה",
        "מיקרופון",
        "מצלמה",
        "לא בשימוש",
        "בשימוש עכשיו: {0}",
        "השתקת המיקרופון",
        "לחיצה על כפתור המיקרופון בווידג'ט משתיקה או מחזירה את המיקרופון של Windows, בכל האפליקציות.",
        "מה בשימוש עכשיו",
        "הווידג'ט מראה איזו אפליקציה משתמשת עכשיו במצלמה או במיקרופון, לפי הרישום של Windows. הוא רק קורא את המידע ולא מפעיל את המצלמה או את המיקרופון.",
        "כיבוי המצלמה",
        "את המצלמה מכבים בהגדרות הפרטיות של Windows. אפשר לפתוח אותן מכאן:",
        "הגדרות פרטיות של המצלמה",
        "הגדרות פרטיות של המיקרופון",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey("מצלמה ומיקרופון")) tr["מצלמה ומיקרופון"] = new[] { "Camera & microphone", "Камера и микрофон", "الكاميرا والميكروفون", "Cámara y micrófono", "Caméra et micro", "Kamera und Mikrofon", "Câmera e microfone", "摄像头和麦克风" };
        if (!tr.ContainsKey("השתק את המיקרופון בלחיצה, וראה אם המצלמה או המיקרופון בשימוש עכשיו, ובאיזו אפליקציה.")) tr["השתק את המיקרופון בלחיצה, וראה אם המצלמה או המיקרופון בשימוש עכשיו, ובאיזו אפליקציה."] = new[] { "Mute the microphone with one click, and see whether the camera or the microphone is in use right now, and by which app.", "Выключайте микрофон одним нажатием и смотрите, используются ли сейчас камера или микрофон и каким приложением.", "اكتم الميكروفون بنقرة واحدة، واعرف إن كانت الكاميرا أو الميكروفون قيد الاستخدام الآن، ومن أي تطبيق.", "Silencia el micrófono con un clic y mira si la cámara o el micrófono se están usando ahora y qué aplicación los usa.", "Coupez le micro en un clic et voyez si la caméra ou le micro est utilisé en ce moment, et par quelle application.", "Mikrofon mit einem Klick stummschalten und sehen, ob Kamera oder Mikrofon gerade benutzt werden – und von welcher App.", "Silencie o microfone com um clique e veja se a câmera ou o microfone estão em uso agora e por qual aplicativo.", "一键将麦克风静音，并查看摄像头或麦克风当前是否正在使用，以及被哪个应用使用。" };
        if (!tr.ContainsKey("המיקרופון פועל")) tr["המיקרופון פועל"] = new[] { "Microphone on", "Микрофон включён", "الميكروفون يعمل", "Micrófono activado", "Micro activé", "Mikrofon an", "Microfone ligado", "麦克风已开启" };
        if (!tr.ContainsKey("המיקרופון מושתק")) tr["המיקרופון מושתק"] = new[] { "Microphone muted", "Микрофон выключен", "الميكروفون مكتوم", "Micrófono silenciado", "Micro coupé", "Mikrofon stumm", "Microfone silenciado", "麦克风已静音" };
        if (!tr.ContainsKey("לא נמצא מיקרופון")) tr["לא נמצא מיקרופון"] = new[] { "No microphone found", "Микрофон не найден", "لم يُعثر على ميكروفون", "No se encontró ningún micrófono", "Aucun micro trouvé", "Kein Mikrofon gefunden", "Nenhum microfone encontrado", "未找到麦克风" };
        if (!tr.ContainsKey("לחץ כדי להשתיק")) tr["לחץ כדי להשתיק"] = new[] { "Click to mute", "Нажмите, чтобы выключить", "انقر للكتم", "Haz clic para silenciar", "Cliquez pour couper", "Klicken zum Stummschalten", "Clique para silenciar", "点击静音" };
        if (!tr.ContainsKey("לחץ כדי לבטל השתקה")) tr["לחץ כדי לבטל השתקה"] = new[] { "Click to unmute", "Нажмите, чтобы включить", "انقر لإلغاء الكتم", "Haz clic para activar", "Cliquez pour réactiver", "Klicken zum Einschalten", "Clique para reativar", "点击取消静音" };
        if (!tr.ContainsKey("מיקרופון")) tr["מיקרופון"] = new[] { "Microphone", "Микрофон", "الميكروفون", "Micrófono", "Micro", "Mikrofon", "Microfone", "麦克风" };
        if (!tr.ContainsKey("מצלמה")) tr["מצלמה"] = new[] { "Camera", "Камера", "الكاميرا", "Cámara", "Caméra", "Kamera", "Câmera", "摄像头" };
        if (!tr.ContainsKey("לא בשימוש")) tr["לא בשימוש"] = new[] { "Not in use", "Не используется", "غير مستخدم", "Sin usar", "Non utilisé", "Nicht in Benutzung", "Não está em uso", "未在使用" };
        if (!tr.ContainsKey("בשימוש עכשיו: {0}")) tr["בשימוש עכשיו: {0}"] = new[] { "In use now: {0}", "Используется сейчас: {0}", "قيد الاستخدام الآن: {0}", "En uso ahora: {0}", "Utilisé en ce moment : {0}", "Gerade in Benutzung: {0}", "Em uso agora: {0}", "正在使用：{0}" };
        if (!tr.ContainsKey("השתקת המיקרופון")) tr["השתקת המיקרופון"] = new[] { "Muting the microphone", "Выключение микрофона", "كتم الميكروفون", "Silenciar el micrófono", "Couper le micro", "Mikrofon stummschalten", "Silenciar o microfone", "麦克风静音" };
        if (!tr.ContainsKey("לחיצה על כפתור המיקרופון בווידג'ט משתיקה או מחזירה את המיקרופון של Windows, בכל האפליקציות.")) tr["לחיצה על כפתור המיקרופון בווידג'ט משתיקה או מחזירה את המיקרופון של Windows, בכל האפליקציות."] = new[] { "Clicking the microphone button on the widget mutes or unmutes your Windows microphone, in every app.", "Кнопка микрофона на виджете выключает или включает микрофон Windows во всех приложениях.", "يؤدي النقر على زر الميكروفون في الودجة إلى كتم ميكروفون Windows أو إلغاء كتمه في كل التطبيقات.", "El botón del micrófono del widget silencia o activa el micrófono de Windows en todas las aplicaciones.", "Le bouton micro du widget coupe ou réactive le micro de Windows, dans toutes les applications.", "Der Mikrofon-Knopf im Widget schaltet das Windows-Mikrofon in allen Apps stumm oder wieder ein.", "O botão do microfone no widget silencia ou reativa o microfone do Windows em todos os aplicativos.", "点击小组件上的麦克风按钮，即可在所有应用中将 Windows 麦克风静音或取消静音。" };
        if (!tr.ContainsKey("מה בשימוש עכשיו")) tr["מה בשימוש עכשיו"] = new[] { "What's in use now", "Что используется сейчас", "ما المستخدم الآن", "Qué se está usando ahora", "Ce qui est utilisé en ce moment", "Was gerade benutzt wird", "O que está em uso agora", "当前使用情况" };
        if (!tr.ContainsKey("הווידג'ט מראה איזו אפליקציה משתמשת עכשיו במצלמה או במיקרופון, לפי הרישום של Windows. הוא רק קורא את המידע ולא מפעיל את המצלמה או את המיקרופון.")) tr["הווידג'ט מראה איזו אפליקציה משתמשת עכשיו במצלמה או במיקרופון, לפי הרישום של Windows. הוא רק קורא את המידע ולא מפעיל את המצלמה או את המיקרופון."] = new[] { "The widget shows which app is using the camera or the microphone right now, from Windows' own records. It only reads this information and never turns on the camera or the microphone.", "Виджет показывает, какое приложение сейчас использует камеру или микрофон, по данным самой Windows. Он только читает эти данные и никогда не включает камеру или микрофон.", "تعرض الودجة التطبيق الذي يستخدم الكاميرا أو الميكروفون الآن، وفق سجلات Windows نفسها. وهي تقرأ هذه المعلومات فقط ولا تشغّل الكاميرا أو الميكروفون أبدًا.", "El widget muestra qué aplicación usa ahora la cámara o el micrófono, según los registros del propio Windows. Solo lee esa información y nunca enciende la cámara ni el micrófono.", "Le widget indique quelle application utilise la caméra ou le micro en ce moment, d'après les données de Windows. Il lit seulement ces informations et n'allume jamais la caméra ni le micro.", "Das Widget zeigt anhand der Windows-eigenen Aufzeichnungen, welche App gerade Kamera oder Mikrofon benutzt. Es liest diese Angaben nur und schaltet Kamera oder Mikrofon nie selbst ein.", "O widget mostra qual aplicativo está usando a câmera ou o microfone agora, com base nos registros do próprio Windows. Ele só lê essas informações e nunca liga a câmera nem o microfone.", "小组件根据 Windows 自身的记录，显示当前正在使用摄像头或麦克风的应用。它只读取这些信息，从不打开摄像头或麦克风。" };
        if (!tr.ContainsKey("כיבוי המצלמה")) tr["כיבוי המצלמה"] = new[] { "Turning off the camera", "Отключение камеры", "إيقاف الكاميرا", "Apagar la cámara", "Désactiver la caméra", "Kamera ausschalten", "Desligar a câmera", "关闭摄像头" };
        if (!tr.ContainsKey("את המצלמה מכבים בהגדרות הפרטיות של Windows. אפשר לפתוח אותן מכאן:")) tr["את המצלמה מכבים בהגדרות הפרטיות של Windows. אפשר לפתוח אותן מכאן:"] = new[] { "You turn off the camera in the Windows privacy settings. You can open them from here:", "Камера отключается в параметрах конфиденциальности Windows. Их можно открыть отсюда:", "يتم إيقاف الكاميرا من إعدادات الخصوصية في Windows. يمكنك فتحها من هنا:", "La cámara se apaga en la configuración de privacidad de Windows. Puedes abrirla desde aquí:", "La caméra se désactive dans les paramètres de confidentialité de Windows. Vous pouvez les ouvrir d'ici :", "Die Kamera wird in den Datenschutzeinstellungen von Windows ausgeschaltet. Sie können sie hier öffnen:", "A câmera é desligada nas configurações de privacidade do Windows. Você pode abri-las daqui:", "摄像头需要在 Windows 隐私设置中关闭。可以从这里打开：" };
        if (!tr.ContainsKey("הגדרות פרטיות של המצלמה")) tr["הגדרות פרטיות של המצלמה"] = new[] { "Camera privacy settings", "Конфиденциальность камеры", "إعدادات خصوصية الكاميرا", "Privacidad de la cámara", "Confidentialité de la caméra", "Datenschutz: Kamera", "Privacidade da câmera", "摄像头隐私设置" };
        if (!tr.ContainsKey("הגדרות פרטיות של המיקרופון")) tr["הגדרות פרטיות של המיקרופון"] = new[] { "Microphone privacy settings", "Конфиденциальность микрофона", "إعدادات خصوصية الميكروفون", "Privacidad del micrófono", "Confidentialité du micro", "Datenschutz: Mikrofon", "Privacidade do microfone", "麦克风隐私设置" };
    }
}
