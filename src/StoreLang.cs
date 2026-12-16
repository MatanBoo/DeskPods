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
    }
}
