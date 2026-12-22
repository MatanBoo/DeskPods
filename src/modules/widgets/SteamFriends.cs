using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

// v0.14.x Steam widget, friends online: read from the user's PUBLIC Steam friends page (steamcommunity.com/profiles/<id>/friends/).
// No Steam Web API key, no login, no cookies. The Steam id comes from the account Steam itself remembers on this PC (loginusers.vdf).
// Only works when the friends list is public; otherwise the widget says so. Nothing is made up.
public static class SteamFriends
{
    public static Func<string, string> TestGet;   // selftest / screenshots: url -> saved html, no network
    public const int RefreshMinutes = 3, RetryMinutes = 5, Show = 6;
    public static string Url(string id64) { return "https://steamcommunity.com/profiles/" + id64 + "/friends/"; }
    static readonly Regex BlockRx = new Regex("<div[^>]*class=\"[^\"]*\\bfriend_block_v2\\b([^\"]*)\"[^>]*>", RegexOptions.IgnoreCase);
    static readonly Regex NameRx = new Regex("class=\"friend_block_content\"[^>]*>(.*?)<br", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    static readonly Regex GameRx = new Regex("class=\"friend_game_link\"[^>]*>(.*?)</span>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    static readonly Regex TagRx = new Regex("<[^>]+>");
    static string Clean(string s)
    {
        s = System.Net.WebUtility.HtmlDecode(TagRx.Replace(s ?? "", "")).Trim();
        s = Regex.Replace(s, "\\s+", " ");
        return s.Length > 64 ? s.Substring(0, 64) : s;
    }
    // every friend on the page (online, in a game, offline). err: "private" (list not public), "page" (not a friends page)
    public static List<SteamFriend> Parse(string html, out string err)
    {
        err = null; var r = new List<SteamFriend>();
        if (string.IsNullOrEmpty(html)) { err = "page"; return null; }
        var ms = BlockRx.Matches(html);
        if (ms.Count == 0)
        {
            if (html.IndexOf("private_profile", StringComparison.Ordinal) >= 0 || html.IndexOf("profile_private_info", StringComparison.Ordinal) >= 0 || html.IndexOf("friends_list_private", StringComparison.Ordinal) >= 0) { err = "private"; return null; }
            if (html.IndexOf("id=\"search_results\"", StringComparison.Ordinal) >= 0 && html.IndexOf("profile_friends", StringComparison.Ordinal) >= 0) return r;   // a public list with no friends
            err = "page"; return null;
        }
        for (int i = 0; i < ms.Count; i++)
        {
            int start = ms[i].Index + ms[i].Length, end = i + 1 < ms.Count ? ms[i + 1].Index : html.Length;
            string block = html.Substring(start, Math.Min(end - start, 8000)), cls = " " + ms[i].Groups[1].Value + " ";
            bool inGame = cls.Contains(" in-game "), online = inGame || cls.Contains(" online ");
            var nm = NameRx.Match(block); if (!nm.Success) continue;
            string name = Clean(nm.Groups[1].Value); if (name == "") continue;
            string game = null;
            if (inGame) { var gm = GameRx.Match(block); if (gm.Success) game = Clean(gm.Groups[1].Value); if (game == "") game = null; }
            r.Add(new SteamFriend { Name = name, Game = game, Online = online });
        }
        return r;
    }
    // in a game first, then online; by name
    public static List<SteamFriend> Online(IEnumerable<SteamFriend> all)
    {
        return (all ?? new SteamFriend[0]).Where(f => f != null && f.Online).OrderBy(f => string.IsNullOrEmpty(f.Game) ? 1 : 0).ThenBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    // pool thread only (never the UI thread). err: "noacct", "net", "private", "page"
    public static List<SteamFriend> Fetch(string id64, out string err)
    {
        err = null;
        if (id64 == null || !Regex.IsMatch(id64, "^7656119[0-9]{10}$")) { err = "noacct"; return null; }
        string html;
        try { var tg = TestGet; html = tg != null ? tg(Url(id64)) : WNet.Get(Url(id64), 15000); }
        catch { err = "net"; return null; }
        return Parse(html, out err);
    }
    // when to ask again: every few minutes, never every tick
    public static bool Due(DateTime lastTry, string lastErr, DateTime now)
    {
        if (lastTry == DateTime.MinValue) return true;
        double m = (now - lastTry).TotalMinutes;
        return lastErr == "noacct" ? false : m >= (lastErr == null ? RefreshMinutes : RetryMinutes);
    }
}

static class SteamFriendsLang
{
    public static readonly string[] KeysForTest = {
        "רשימת החברים פרטית",
        "כדי לראות מי מחובר, רשימת החברים צריכה להיות ציבורית בהגדרות הפרטיות של Steam.",
        "אין חיבור ל-Steam",
        "לא ניתן לקרוא את רשימת החברים כרגע. ננסה שוב בעוד כמה דקות.",
        "לא נמצא חשבון Steam במחשב הזה.",
        "לא התעדכן כרגע. מוצגת הרשימה מ-{0}.",
        "מי מהחברים מחובר ומה הוא משחק, מדף החברים הציבורי שלך ב-Steam. בלי סיסמה ובלי מפתח. דורש אינטרנט ורשימת חברים ציבורית; מתעדכן כל 3 דקות.",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey(KeysForTest[0])) tr[KeysForTest[0]] = new[] { "Friends list is private", "Список друзей скрыт", "قائمة الأصدقاء خاصة", "La lista de amigos es privada", "La liste d'amis est privée", "Freundesliste ist privat", "A lista de amigos é privada", "好友列表为私密" };
        if (!tr.ContainsKey(KeysForTest[1])) tr[KeysForTest[1]] = new[] { "To see who's online, your friends list needs to be public in Steam's privacy settings.", "Чтобы видеть, кто в сети, список друзей должен быть открытым в настройках приватности Steam.", "لرؤية من متصل، يجب أن تكون قائمة الأصدقاء عامة في إعدادات الخصوصية في Steam.", "Para ver quién está conectado, tu lista de amigos debe ser pública en la configuración de privacidad de Steam.", "Pour voir qui est en ligne, ta liste d'amis doit être publique dans les paramètres de confidentialité de Steam.", "Damit du siehst, wer online ist, muss deine Freundesliste in den Steam-Privatsphäre-Einstellungen öffentlich sein.", "Para ver quem está online, sua lista de amigos precisa ser pública nas configurações de privacidade do Steam.", "要查看谁在线，需要在 Steam 隐私设置中将好友列表设为公开。" };
        if (!tr.ContainsKey(KeysForTest[2])) tr[KeysForTest[2]] = new[] { "Can't reach Steam", "Нет связи со Steam", "لا يوجد اتصال بـ Steam", "Sin conexión con Steam", "Steam injoignable", "Keine Verbindung zu Steam", "Sem conexão com o Steam", "无法连接 Steam" };
        if (!tr.ContainsKey(KeysForTest[3])) tr[KeysForTest[3]] = new[] { "Can't read the friends list right now. We'll try again in a few minutes.", "Сейчас не удаётся прочитать список друзей. Попробуем снова через несколько минут.", "تعذّرت قراءة قائمة الأصدقاء الآن. سنحاول مجددًا بعد بضع دقائق.", "No se puede leer la lista de amigos ahora. Lo intentaremos de nuevo en unos minutos.", "Impossible de lire la liste d'amis pour l'instant. Nouvel essai dans quelques minutes.", "Die Freundesliste kann gerade nicht gelesen werden. Wir versuchen es in ein paar Minuten erneut.", "Não foi possível ler a lista de amigos agora. Tentaremos de novo em alguns minutos.", "暂时无法读取好友列表，几分钟后会再试。" };
        if (!tr.ContainsKey(KeysForTest[4])) tr[KeysForTest[4]] = new[] { "No Steam account found on this PC.", "На этом компьютере не найдена учётная запись Steam.", "لم يتم العثور على حساب Steam على هذا الكمبيوتر.", "No se encontró ninguna cuenta de Steam en este PC.", "Aucun compte Steam trouvé sur ce PC.", "Kein Steam-Konto auf diesem PC gefunden.", "Nenhuma conta Steam encontrada neste PC.", "此电脑上未找到 Steam 账户。" };
        if (!tr.ContainsKey(KeysForTest[5])) tr[KeysForTest[5]] = new[] { "Not updated right now. Showing the list from {0}.", "Сейчас не обновилось. Показан список от {0}.", "لم يتم التحديث الآن. تُعرض القائمة من {0}.", "No se actualizó ahora. Se muestra la lista de las {0}.", "Pas de mise à jour pour l'instant. Liste de {0} affichée.", "Gerade nicht aktualisiert. Liste von {0} wird angezeigt.", "Não atualizou agora. Mostrando a lista de {0}.", "暂未更新，显示 {0} 的列表。" };
        if (!tr.ContainsKey(KeysForTest[6])) tr[KeysForTest[6]] = new[] { "Which friends are online and what they're playing, from your public Steam friends page. No password and no key. Needs internet and a public friends list; updates every 3 minutes.", "Кто из друзей в сети и во что играет — с вашей открытой страницы друзей Steam. Без пароля и без ключа. Нужен интернет и открытый список друзей; обновляется каждые 3 минуты.", "من من الأصدقاء متصل وماذا يلعب، من صفحة أصدقائك العامة في Steam. بدون كلمة مرور وبدون مفتاح. يتطلب إنترنت وقائمة أصدقاء عامة؛ يتحدّث كل 3 دقائق.", "Qué amigos están conectados y a qué juegan, desde tu página pública de amigos de Steam. Sin contraseña ni clave. Necesita internet y una lista de amigos pública; se actualiza cada 3 minutos.", "Quels amis sont en ligne et à quoi ils jouent, depuis ta page d'amis Steam publique. Sans mot de passe ni clé. Nécessite internet et une liste d'amis publique ; mise à jour toutes les 3 minutes.", "Welche Freunde online sind und was sie spielen – von deiner öffentlichen Steam-Freundesseite. Ohne Passwort und ohne Schlüssel. Braucht Internet und eine öffentliche Freundesliste; aktualisiert alle 3 Minuten.", "Quais amigos estão online e o que estão jogando, da sua página pública de amigos do Steam. Sem senha e sem chave. Requer internet e lista de amigos pública; atualiza a cada 3 minutos.", "从你公开的 Steam 好友页面显示哪些好友在线以及正在玩什么。无需密码和密钥。需要联网并公开好友列表；每 3 分钟更新一次。" };
    }
}
