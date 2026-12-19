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
    }
}
