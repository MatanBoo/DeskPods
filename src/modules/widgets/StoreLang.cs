using System.Collections.Generic;

// Widget store: Download for community widgets, and the full-delete confirmation. Hebrew is the key; en, ru, ar, es, fr, de, pt, zh.
static class StoreLang
{
    public static readonly string[] KeysForTest = {
        "הורד",
        "מחיקת ווידג'ט",
        "למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות.",
        "למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות.",
    };
    // Store build only. The GitHub build keeps the store sentences above.
    public static readonly string[] PackKeysForTest = {
        "עוד לא הוספת ווידג'טים.",
        "הוסף ווידג'ט",
        "למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב.",
        "ווידג'טים מוכנים",
        OwnerWidgets.AddNote,
        "ווידג'ט של DeskPods.",
        "חיפוש ווידג'טים…",
        "אין ווידג'טים להוספה.",
        "מסיר את הווידג'ט מהווידג'טים שלך. אפשר להוסיף אותו שוב.",
        OwnerWidgets.SearchNote,
        OwnerWidgets.PageNote,
        OwnerWidgets.ModulesNote,
        OwnerWidgets.VerifyNote,
        OwnerWidgets.NetNote,
        OwnerWidgets.SplitNote,
        OwnerWidgets.ModuleLoadNote,
        "חיפוש ווידג'טים…",
    };
    public static void Add(Dictionary<string, string[]> tr)
    {
        if (!tr.ContainsKey("הורד")) tr["הורד"] = new[] { "Download", "Скачать", "تنزيل", "Descargar", "Télécharger", "Herunterladen", "Baixar", "下载" };
        if (!tr.ContainsKey("מחיקת ווידג'ט")) tr["מחיקת ווידג'ט"] = new[] { "Delete widget", "Удаление виджета", "حذف الأداة", "Eliminar widget", "Supprimer le widget", "Widget löschen", "Excluir widget", "删除小组件" };
        if (!tr.ContainsKey("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות.")) tr["למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב מהחנות."] = new[] {
            "Delete \"{0}\"? It will be removed from your widgets and its settings will be reset. You can add it again from the store.",
            "Удалить «{0}»? Он будет убран из ваших виджетов, а его настройки сброшены. Его можно снова добавить из магазина.",
            "حذف \"{0}\"؟ ستُزال من أدواتك وستُصفّر إعداداتها. يمكنك إضافتها مرة أخرى من المتجر.",
            "¿Eliminar \"{0}\"? Se quitará de tus widgets y su configuración se restablecerá. Puedes volver a agregarlo desde la tienda.",
            "Supprimer « {0} » ? Il sera retiré de vos widgets et ses réglages seront réinitialisés. Vous pourrez le rajouter depuis la boutique.",
            "„{0}“ löschen? Es wird aus Ihren Widgets entfernt und seine Einstellungen werden zurückgesetzt. Sie können es im Store wieder hinzufügen.",
            "Excluir \"{0}\"? Ele será removido dos seus widgets e as configurações dele serão redefinidas. Você pode adicioná-lo de novo pela loja.",
            "要删除“{0}”吗？它会从你的小组件中移除，设置会恢复为默认。之后可以在商店里重新添加。" };
        if (!tr.ContainsKey("למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות.")) tr["למחוק את \"{0}\"? הוא יימחק מהמחשב, כולל הקבצים שהורדו וההגדרות שלו. אפשר להוריד אותו שוב מהחנות."] = new[] {
            "Delete \"{0}\"? It will be deleted from this PC, including the downloaded files and its settings. You can download it again from the store.",
            "Удалить «{0}»? Он будет удалён с компьютера вместе со скачанными файлами и настройками. Его можно снова скачать из магазина.",
            "حذف \"{0}\"؟ سيُحذف من هذا الكمبيوتر، بما في ذلك الملفات التي تم تنزيلها وإعداداته. يمكنك تنزيله مرة أخرى من المتجر.",
            "¿Eliminar \"{0}\"? Se eliminará de este PC, incluidos los archivos descargados y su configuración. Puedes volver a descargarlo desde la tienda.",
            "Supprimer « {0} » ? Il sera supprimé de ce PC, y compris les fichiers téléchargés et ses réglages. Vous pourrez le retélécharger depuis la boutique.",
            "„{0}“ löschen? Es wird von diesem PC gelöscht, einschließlich der heruntergeladenen Dateien und seiner Einstellungen. Sie können es im Store erneut herunterladen.",
            "Excluir \"{0}\"? Ele será excluído deste PC, inclusive os arquivos baixados e as configurações dele. Você pode baixá-lo de novo pela loja.",
            "要删除“{0}”吗？它会从这台电脑上删除，包括已下载的文件和它的设置。之后可以在商店里重新下载。" };
        if (!tr.ContainsKey("עוד לא הוספת ווידג'טים.")) tr["עוד לא הוספת ווידג'טים."] = new[] { "You haven't added any widgets yet.", "Вы ещё не добавили виджеты.", "لم تُضف أي ودجات بعد.", "Aún no has agregado widgets.", "Vous n'avez pas encore ajouté de widgets.", "Du hast noch keine Widgets hinzugefügt.", "Você ainda não adicionou widgets.", "你还没有添加小组件。" };
        if (!tr.ContainsKey("הוסף ווידג'ט")) tr["הוסף ווידג'ט"] = new[] { "Add a widget", "Добавить виджет", "أضف ودجة", "Agregar un widget", "Ajouter un widget", "Widget hinzufügen", "Adicionar um widget", "添加小组件" };
        if (!tr.ContainsKey("למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב.")) tr["למחוק את \"{0}\"? הוא יוסר מהווידג'טים שלך וההגדרות שלו יתאפסו. אפשר להוסיף אותו שוב."] = new[] {
            "Delete \"{0}\"? It will be removed from your widgets and its settings will be reset. You can add it again.",
            "Удалить «{0}»? Он будет убран из ваших виджетов, а его настройки сброшены. Его можно добавить снова.",
            "حذف \"{0}\"؟ ستُزال من ودجاتك وستُصفّر إعداداتها. يمكنك إضافتها مرة أخرى.",
            "¿Eliminar \"{0}\"? Se quitará de tus widgets y su configuración se restablecerá. Puedes volver a agregarlo.",
            "Supprimer « {0} » ? Il sera retiré de vos widgets et ses réglages seront réinitialisés. Vous pourrez le rajouter.",
            "„{0}“ löschen? Es wird aus deinen Widgets entfernt und seine Einstellungen werden zurückgesetzt. Du kannst es wieder hinzufügen.",
            "Excluir \"{0}\"? Ele será removido dos seus widgets e as configurações dele serão redefinidas. Você pode adicioná-lo de novo.",
            "要删除“{0}”吗？它会从你的小组件中移除，设置会恢复为默认。之后可以重新添加。" };
        if (!tr.ContainsKey("ווידג'טים מוכנים")) tr["ווידג'טים מוכנים"] = new[] { "Ready to add", "Готовы к добавлению", "جاهزة للإضافة", "Listos para agregar", "Prêts à ajouter", "Bereit zum Hinzufügen", "Prontos para adicionar", "可以添加" };
        if (!tr.ContainsKey(OwnerWidgets.AddNote)) tr[OwnerWidgets.AddNote] = new[] {
            "DeskPods widgets. They are installed with the app, and you can add each one to the desktop or remove it.",
            "Виджеты DeskPods. Они установлены вместе с приложением, и каждый можно добавить на рабочий стол или удалить.",
            "ودجات DeskPods. إنها مثبّتة مع التطبيق، ويمكنك إضافة كل واحدة إلى سطح المكتب أو حذفها.",
            "Widgets de DeskPods. Se instalan con la aplicación, y puedes agregar cada uno al escritorio o eliminarlo.",
            "Widgets DeskPods. Ils sont installés avec l'application, et vous pouvez ajouter chacun au bureau ou le supprimer.",
            "DeskPods-Widgets. Sie sind mit der App installiert, und du kannst jedes auf den Desktop legen oder entfernen.",
            "Widgets do DeskPods. Eles vêm instalados com o aplicativo, e você pode adicionar cada um à área de trabalho ou removê-lo.",
            "DeskPods 的小组件。它们随应用一起安装，你可以把每一个加到桌面，也可以删除。" };
        if (!tr.ContainsKey("ווידג'ט של DeskPods.")) tr["ווידג'ט של DeskPods."] = new[] { "A DeskPods widget.", "Виджет DeskPods.", "ودجة من DeskPods.", "Un widget de DeskPods.", "Un widget DeskPods.", "Ein DeskPods-Widget.", "Um widget do DeskPods.", "DeskPods 的小组件。" };
        if (!tr.ContainsKey("חיפוש ווידג'טים…")) tr["חיפוש ווידג'טים…"] = new[] { "Search widgets…", "Поиск виджетов…", "البحث في الودجات…", "Buscar widgets…", "Rechercher des widgets…", "Widgets suchen…", "Pesquisar widgets…", "搜索小组件…" };
        if (!tr.ContainsKey("אין ווידג'טים להוספה.")) tr["אין ווידג'טים להוספה."] = new[] { "There are no widgets to add.", "Нет виджетов для добавления.", "لا توجد ودجات للإضافة.", "No hay widgets para agregar.", "Il n'y a pas de widgets à ajouter.", "Es gibt keine Widgets zum Hinzufügen.", "Não há widgets para adicionar.", "没有可添加的小组件。" };
        if (!tr.ContainsKey("מסיר את הווידג'ט מהווידג'טים שלך. אפשר להוסיף אותו שוב.")) tr["מסיר את הווידג'ט מהווידג'טים שלך. אפשר להוסיף אותו שוב."] = new[] { "Removes the widget from your widgets. You can add it again.", "Убирает виджет из ваших виджетов. Его можно добавить снова.", "يزيل الودجة من ودجاتك. يمكنك إضافتها مرة أخرى.", "Quita el widget de tus widgets. Puedes volver a agregarlo.", "Retire le widget de vos widgets. Vous pourrez le rajouter.", "Entfernt das Widget aus deinen Widgets. Du kannst es wieder hinzufügen.", "Remove o widget dos seus widgets. Você pode adicioná-lo de novo.", "会把这个小组件从你的小组件里去掉。之后可以重新添加。" };
        if (!tr.ContainsKey(OwnerWidgets.SearchNote)) tr[OwnerWidgets.SearchNote] = new[] {
            "Search inside the app across settings, widgets, and folders. Name matches come first, with description matches under them.",
            "Поиск внутри приложения по настройкам, виджетам и папкам. Совпадения по имени идут первыми, а под ними — совпадения по описанию.",
            "بحث داخل التطبيق في الإعدادات والودجات والمجلدات. تطابقات الاسم تظهر أولًا، وتحتها تطابقات الوصف.",
            "Búsqueda dentro de la aplicación por ajustes, widgets y carpetas. Las coincidencias por nombre aparecen primero, y debajo las coincidencias por descripción.",
            "Recherche dans l'application parmi les réglages, les widgets et les dossiers. Les correspondances par nom apparaissent en premier, et celles de la description en dessous.",
            "Suche in der App nach Einstellungen, Widgets und Ordnern. Treffer im Namen stehen zuerst, darunter Treffer in der Beschreibung.",
            "Pesquisa dentro do aplicativo por configurações, widgets e pastas. As correspondências pelo nome aparecem primeiro, e abaixo delas as correspondências pela descrição.",
            "在应用内按设置、小组件和文件夹搜索。名称匹配排在前面，描述匹配排在下面。" };
        if (!tr.ContainsKey(OwnerWidgets.PageNote)) tr[OwnerWidgets.PageNote] = new[] {
            "Turn each widget on or off, and change its settings.",
            "Включайте и выключайте каждый виджет и меняйте его настройки.",
            "يمكنك تشغيل كل ودجة أو إيقافها وتغيير إعداداتها.",
            "Activa o desactiva cada widget y cambia su configuración.",
            "Activez ou désactivez chaque widget et modifiez ses réglages.",
            "Schalte jedes Widget ein oder aus und ändere seine Einstellungen.",
            "Ligue ou desligue cada widget e altere as configurações dele.",
            "可以打开或关闭每个小组件，并更改它的设置。" };
        if (!tr.ContainsKey(OwnerWidgets.ModulesNote)) tr[OwnerWidgets.ModulesNote] = new[] {
            "Modules in Settings: turn off, delete, or reinstall each of the 8 features on its own (desktop folders, widgets, games folder, in-app search, locked folders, extra widgets, Recycle Bin, and Game Mode).",
            "Модули в настройках: каждую из 8 функций можно отдельно выключить, удалить или установить снова (папки рабочего стола, виджеты, папка игр, поиск в приложении, заблокированные папки, дополнительные виджеты, корзина и игровой режим).",
            "الوحدات في الإعدادات: يمكن إيقاف كل واحدة من الميزات الثماني أو حذفها أو إعادة تثبيتها على حدة (مجلدات سطح المكتب، والأدوات، ومجلد الألعاب، والبحث داخل التطبيق، والمجلدات المقفلة، وأدوات إضافية، وسلة المحذوفات، ووضع الألعاب).",
            "Módulos en Ajustes: puedes apagar, eliminar o reinstalar cada una de las 8 funciones por separado (carpetas del escritorio, widgets, carpeta de juegos, búsqueda en la aplicación, carpetas bloqueadas, widgets adicionales, Papelera y Modo juego).",
            "Modules dans les réglages : désactivez, supprimez ou réinstallez chacune des 8 fonctions séparément (dossiers du bureau, widgets, dossier de jeux, recherche dans l'application, dossiers verrouillés, widgets supplémentaires, Corbeille et Mode jeu).",
            "Module in den Einstellungen: jede der 8 Funktionen einzeln ausschalten, löschen oder neu installieren (Desktop-Ordner, Widgets, Spieleordner, Suche in der App, gesperrte Ordner, weitere Widgets, Papierkorb und Spielmodus).",
            "Módulos em Configurações: desligue, exclua ou reinstale cada um dos 8 recursos separadamente (pastas da área de trabalho, widgets, pasta de jogos, pesquisa no aplicativo, pastas bloqueadas, widgets extras, Lixeira e Modo de jogo).",
            "设置中的模块：可以单独关闭、删除或重新安装这 8 项功能（桌面文件夹、小组件、游戏文件夹、应用内搜索、锁定文件夹、额外小组件、回收站和游戏模式）。" };
        if (!tr.ContainsKey(OwnerWidgets.VerifyNote)) tr[OwnerWidgets.VerifyNote] = new[] {
            "Verify and Repair in Settings, on the About page: checks DeskPods.exe, the module files, and the widgets installed with the app, reports any problem, and offers a one-click Repair with a backup first.",
            "Проверка и исправление в настройках, на странице «О программе»: проверяет DeskPods.exe, файлы модулей и виджеты, установленные вместе с приложением, сообщает о проблеме и предлагает исправление одним нажатием, сначала сохраняя резервную копию.",
            "التحقق والإصلاح في الإعدادات، في صفحة حول: يفحص DeskPods.exe وملفات الوحدات والأدوات المثبّتة مع التطبيق، ويبلّغ عن أي مشكلة، ويعرض إصلاحًا بنقرة واحدة مع نسخة احتياطية أولًا.",
            "Verificar y reparar en Ajustes, en la página Acerca de: comprueba DeskPods.exe, los archivos de módulos y los widgets instalados con la aplicación, informa de cualquier problema y ofrece una reparación con un clic, con una copia de seguridad primero.",
            "Vérifier et réparer dans les réglages, sur la page À propos : contrôle DeskPods.exe, les fichiers de modules et les widgets installés avec l'application, signale tout problème et propose une réparation en un clic, avec une sauvegarde au préalable.",
            "Prüfen und Reparieren in den Einstellungen, auf der Seite Info: prüft DeskPods.exe, die Moduldateien und die mit der App installierten Widgets, meldet jedes Problem und bietet eine Reparatur mit einem Klick, zuerst mit einer Sicherung.",
            "Verificar e reparar em Configurações, na página Sobre: confere o DeskPods.exe, os arquivos de módulos e os widgets instalados com o aplicativo, informa qualquer problema e oferece um reparo com um clique, com backup antes.",
            "设置中“关于”页的验证和修复：检查 DeskPods.exe、模块文件以及随应用安装的小组件，报告问题，并在先备份后提供一键修复。" };
        if (!tr.ContainsKey(OwnerWidgets.NetNote)) tr[OwnerWidgets.NetNote] = new[] {
            "Automatic labels on widgets that show whether they connect to the internet and which sites they contact.",
            "Автоматические метки на виджетах: подключаются ли они к интернету и к каким сайтам.",
            "تسميات تلقائية على الأدوات تبيّن إن كانت تتصل بالإنترنت وإلى أي مواقع.",
            "Etiquetas automáticas en los widgets que muestran si se conectan a internet y a qué sitios.",
            "Des libellés automatiques sur les widgets, qui indiquent s'ils se connectent à Internet et quels sites ils contactent.",
            "Automatische Hinweise auf den Widgets, die zeigen, ob sie sich mit dem Internet verbinden und welche Seiten sie kontaktieren.",
            "Rótulos automáticos nos widgets que mostram se eles se conectam à internet e quais sites eles contatam.",
            "小组件上的自动标签，显示它们是否联网以及会访问哪些网站。" };
        if (!tr.ContainsKey(OwnerWidgets.SplitNote)) tr[OwnerWidgets.SplitNote] = new[] {
            "Real module split: all 8 feature modules (desktop folders, widgets, games folder, in-app search, locked folders, extra widgets, Recycle Bin, and Game Mode) now live in separate DLL files under modules\\ instead of inside DeskPods.exe, shrinking DeskPods.exe from ~5.06 MB to ~3.91 MB.",
            "Настоящее разделение модулей: все 8 модулей функций (папки рабочего стола, виджеты, папка игр, поиск в приложении, заблокированные папки, дополнительные виджеты, корзина и игровой режим) теперь лежат в отдельных файлах DLL в папке modules\\, а не внутри DeskPods.exe. DeskPods.exe уменьшился примерно с 5,06 МБ до 3,91 МБ.",
            "فصل حقيقي للوحدات: وحدات الميزات الثماني كلها (مجلدات سطح المكتب، والأدوات، ومجلد الألعاب، والبحث داخل التطبيق، والمجلدات المقفلة، وأدوات إضافية، وسلة المحذوفات، ووضع الألعاب) أصبحت الآن في ملفات DLL منفصلة داخل مجلد modules\\ بدل أن تكون داخل DeskPods.exe، وصغر حجم DeskPods.exe من نحو 5.06 ميغابايت إلى نحو 3.91 ميغابايت.",
            "Separación real de módulos: los 8 módulos de funciones (carpetas del escritorio, widgets, carpeta de juegos, búsqueda en la app, carpetas bloqueadas, widgets adicionales, Papelera y modo juego) ahora están en archivos DLL separados dentro de modules\\, en lugar de dentro de DeskPods.exe. DeskPods.exe bajó de unos 5,06 MB a unos 3,91 MB.",
            "Vraie séparation des modules : les 8 modules de fonctions (dossiers du bureau, widgets, dossier Jeux, recherche dans l'application, dossiers verrouillés, widgets supplémentaires, Corbeille et mode jeu) sont maintenant dans des fichiers DLL séparés sous modules\\, au lieu d'être dans DeskPods.exe. DeskPods.exe est passé d'environ 5,06 Mo à environ 3,91 Mo.",
            "Echte Modultrennung: Alle 8 Funktionsmodule (Desktop-Ordner, Widgets, Spieleordner, Suche in der App, gesperrte Ordner, weitere Widgets, Papierkorb und Spielmodus) liegen jetzt in eigenen DLL-Dateien unter modules\\ statt in DeskPods.exe. DeskPods.exe ist von etwa 5,06 MB auf etwa 3,91 MB geschrumpft.",
            "Separação real dos módulos: os 8 módulos de recursos (pastas da área de trabalho, widgets, pasta de jogos, pesquisa no aplicativo, pastas bloqueadas, widgets extras, Lixeira e modo de jogo) agora ficam em arquivos DLL separados em modules\\, em vez de dentro do DeskPods.exe. O DeskPods.exe diminuiu de cerca de 5,06 MB para cerca de 3,91 MB.",
            "真正的模块拆分：全部 8 个功能模块（桌面文件夹、小组件、游戏文件夹、应用内搜索、锁定文件夹、额外小组件、回收站和游戏模式）现在位于 modules\\ 下的独立 DLL 文件中，而不再放在 DeskPods.exe 里。DeskPods.exe 从大约 5.06 MB 缩小到大约 3.91 MB。" };
        if (!tr.ContainsKey(OwnerWidgets.ModuleLoadNote)) tr[OwnerWidgets.ModuleLoadNote] = new[] {
            "Turning off or deleting a module now genuinely prevents its code from loading, and a deleted module stays removed until you use Repair.",
            "Выключение или удаление модуля теперь действительно не даёт его коду загрузиться, а удалённый модуль остаётся удалённым, пока вы не используете исправление.",
            "إيقاف وحدة أو حذفها يمنع الآن فعلًا تحميل شيفرتها، والوحدة المحذوفة تبقى محذوفة حتى تستخدم الإصلاح.",
            "Apagar o eliminar un módulo ahora impide de verdad que se cargue su código, y un módulo eliminado sigue quitado hasta que uses Reparar.",
            "Désactiver ou supprimer un module empêche maintenant vraiment le chargement de son code, et un module supprimé reste retiré jusqu'à ce que vous utilisiez Réparer.",
            "Ein Modul auszuschalten oder zu löschen verhindert jetzt wirklich, dass sein Code geladen wird. Ein gelöschtes Modul bleibt entfernt, bis du Reparieren verwendest.",
            "Desligar ou excluir um módulo agora impede de verdade que o código dele seja carregado, e um módulo excluído continua removido até você usar Reparar.",
            "关闭或删除模块后，现在会真正阻止其代码加载。已删除的模块会保持移除，直到你使用修复。" };
    }
}
