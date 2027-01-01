// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Globalization;

// Each row follows Codes, without the automatic option.
internal static partial class T {
    internal static string ScanSteam {get{return Pick("Сканувати Steam","Scan Steam","Steam durchsuchen","Skanuj Steam","Analyser Steam","Escanear Steam");}}
    internal static string Scanning {get{return Pick("Сканування…","Scanning…","Suche läuft…","Skanowanie…","Analyse…","Buscando…");}}
    internal static string ScanFailed {get{return Pick("Не вдалося прочитати всі бібліотеки Steam.","Could not read all Steam libraries.","Nicht alle Steam-Bibliotheken sind verfügbar.","Nie można odczytać wszystkich bibliotek Steam.","Certaines bibliothèques Steam sont inaccessibles.","No se pudieron leer todas las bibliotecas de Steam.");}}
    internal static string FoundSteam {get{return Pick("Знайдено ігор — {0}. Перевірено бібліотек — {1}.","Games found — {0}. Libraries scanned — {1}.","Spiele gefunden — {0}. Bibliotheken geprüft — {1}.","Znalezione gry — {0}. Biblioteki — {1}.","Jeux trouvés — {0}. Bibliothèques analysées — {1}.","Juegos encontrados — {0}. Bibliotecas examinadas — {1}.");}}
    internal static string SetupDone {get{return Pick("Калібрування завершено. Усі 7 профілів готові.","Calibration complete. All 7 presets are ready.","Kalibrierung abgeschlossen. Alle 7 Profile sind bereit.","Kalibracja zakończona. Wszystkie 7 profili są gotowe.","Calibrage terminé. Les 7 profils sont prêts.","Calibración completada. Los 7 perfiles están listos.");}}
    internal static string SaveBackground {get{return Pick("Натисни «Зберегти», щоб увімкнути фонове перемикання.","Click Save to enable background switching.","Klicke auf Speichern, um den Hintergrundmodus zu aktivieren.","Kliknij Zapisz, aby włączyć przełączanie w tle.","Cliquez sur Enregistrer pour activer la bascule en arrière-plan.","Pulsa Guardar para activar el cambio en segundo plano.");}}
    internal static string[] QuickLabels {get{return new[]{
        Pick("Автоперемикання","Auto switching","Auto-Wechsel","Autozmiana","Mode auto","Cambio auto"),
        Pick("Повертати профіль","Restore preset","Profil zurück","Przywróć profil","Rétablir le profil","Restaurar perfil"),
        Pick("Ігри Steam","Steam detection","Steam-Spiele","Gry Steam","Jeux Steam","Juegos de Steam"),
        Pick("Автозапуск","Windows startup","Autostart","Autostart","Démarrage","Inicio automático")};}}
    internal static string[] QuickHints {get{return new[]{Switch,Restore,Steam,Startup};}}
    internal static string CustomGroup {get{return Pick("Власні","Custom","Eigene","Własne","Perso","Personal");}}
    internal static string QuickName(int i){
        if(i<0)return Pick("Авто","Auto","Auto","Auto","Auto","Auto");
        if(i<4)return Profiles[i];
        return (i-3).ToString();
    }
    internal static string Background {get{return Pick("Фонове перемикання (бета)","Background switching (beta)","Im Hintergrund wechseln (Beta)","Przełączanie w tle (beta)","Bascule en arrière-plan (bêta)","Cambio en segundo plano (beta)");}}
    internal static string Setup {get{return Pick("Калібрувати пристрій","Calibrate device","Gerät kalibrieren","Kalibruj urządzenie","Calibrer le périphérique","Calibrar dispositivo");}}
    internal static string NeedSetup {get{return Pick("Потрібне калібрування","Calibration required","Kalibrierung erforderlich","Wymagana kalibracja","Calibrage requis","Se requiere calibración");}}
    internal static string ReadyProfiles {get{return Pick("Готово · 7 профілів","Ready · 7 presets","Bereit · 7 Profile","Gotowe · 7 profili","Prêt · 7 profils","Listo · 7 perfiles");}}
    internal static string CloseAccess {get{return Pick("Закрий Dolby Access","Close Dolby Access","Dolby Access schließen","Zamknij Dolby Access","Fermez Dolby Access","Cierra Dolby Access");}}
    internal static string WaitIdle {get{return Pick("Дочекайся завершення перемикання та закрий програму, для якої діє правило.","Wait for switching to finish and close the app that triggered the rule.","Wechsel abwarten und die aktive Regel-App schließen.","Poczekaj na zakończenie zmiany i zamknij aplikację z aktywną regułą.","Attendez la fin du changement et fermez l’application concernée.","Espera a que termine el cambio y cierra la aplicación de la regla activa.");}}
    internal static string Calibrating {get{return Pick("Калібрування…","Calibrating…","Kalibrierung…","Kalibracja…","Calibrage…","Calibrando…");}}
    internal static string SetupInfo {get{return Pick("Увімкни Dolby Atmos для навушників і закрий Dolby Access. Утиліта відкриє його, перемкне всі 7 профілів і поверне початковий. Звук тимчасово зміниться. Не змінюй пристрій. Параметри зберігаються локально.","Enable Dolby Atmos for Headphones and close Dolby Access. Calibration opens it, cycles through 7 presets and restores the original. Audio will change briefly. Keep the same output connected. Settings stay on this PC.","Dolby Atmos for Headphones aktivieren und Dolby Access schließen. Zur Kalibrierung wird es geöffnet. Alle 7 Profile werden getestet und das ursprüngliche wiederhergestellt. Der Klang ändert sich kurz. Gerät nicht wechseln. Lokale Speicherung.","Włącz Dolby Atmos for Headphones i zamknij Dolby Access. Kalibracja otworzy aplikację, sprawdzi 7 profili i przywróci poprzedni. Dźwięk na chwilę się zmieni. Nie zmieniaj urządzenia. Dane pozostają na komputerze.","Activez Dolby Atmos for Headphones et fermez Dolby Access. Le calibrage ouvre l’application, parcourt les 7 profils et restaure le profil initial. Le son changera brièvement. Ne changez pas de sortie. Données locales.","Activa Dolby Atmos for Headphones y cierra Dolby Access. La calibración lo abrirá, probará los 7 perfiles y restaurará el original. El sonido cambiará brevemente. No cambies de dispositivo. Los datos se guardan localmente.");}}
    internal static string BackgroundHint {get{return Pick("Залиш Dolby Access закритим. Його індикатор може показувати старий профіль. Після редагування профілів повтори калібрування.","Keep Dolby Access closed. Its indicator can be stale. Recalibrate after editing presets.","Dolby Access geschlossen lassen. Die Anzeige kann veraltet sein. Nach Profiländerungen neu kalibrieren.","Zamknij Dolby Access. Wskaźnik może być nieaktualny. Po edycji profili ponów kalibrację.","Gardez Dolby Access fermé. Son indicateur peut être obsolète. Recalibrez après modification des profils.","Mantén Dolby Access cerrado. Su indicador puede quedar desactualizado. Recalibra tras editar perfiles.");}}
    internal static string LastProfile {get{return Pick("Останній профіль","Last known preset","Letztes Profil","Ostatni profil","Dernier profil","Último perfil");}}
    internal static readonly string[] Codes = {"auto","uk","en","de","pl","fr","es"};
    internal static readonly string[] Labels = {"","Українська","English","Deutsch","Polski","Français","Español"};
    static volatile int index = 1;
    internal static int Resolve(string code, string systemLanguage) {
        int i = Array.IndexOf(Codes, code == "auto" ? systemLanguage : code);
        return i > 0 ? i : 2;
    }
    internal static void Use(string code) {
        index = Resolve(code, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) - 1;
    }
    static string Pick(params string[] values) { return values[index]; }
    internal static string AtmosState(bool on){return on?
        Pick("увімкнено","on","ein","włączony","activé","activo"):
        Pick("вимкнено","off","aus","wyłączony","désactivé","inactivo");}
    internal static string Unknown {get{return Pick("невідомо","unknown","unbekannt","nieznany","inconnu","desconocido");}}
    internal static string[] AtmosModes { get { return new[]{
        Pick("Без змін","Unchanged","Unverändert","Bez zmian","Inchangé","Sin cambios"),
        Pick("Увімкнути","On","Ein","Włącz","Activer","Activar"),
        Pick("Вимкнути","Off","Aus","Wyłącz","Désactiver","Desactivar")}; } }
    internal static string AtmosError { get { return Pick("Перевірте просторовий звук у Windows","Check Windows spatial sound","Raumklang in Windows prüfen","Sprawdź dźwięk przestrzenny w Windows","Vérifiez le son spatial Windows","Revisa el sonido espacial de Windows"); } }
    internal static string[] Profiles { get { return new[]{Game,Movie,Music,Voice,Custom1,Custom2,Custom3}; } }
    internal static string Theme { get { return Pick("Тема","Theme","Design","Motyw","Thème","Tema"); } }
    internal static string[] Modes { get { return new[]{
        Pick("Темна","Dark","Dunkel","Ciemny","Sombre","Oscuro"),
        Pick("Світла","Light","Hell","Jasny","Clair","Claro"),
        Pick("Системна","System","System","Systemowy","Système","Sistema")
    }; } }
    internal static string Idle { get { return Pick("Очікую на програму","Waiting for an app","Warte auf eine App","Oczekiwanie na aplikację","En attente d’une application","Esperando una aplicación"); } }
    internal static string NoDisplay { get { return Pick("Немає доступного екрана","No display available","Kein Bildschirm verfügbar","Brak dostępnego ekranu","Aucun écran disponible","No hay pantalla disponible"); } }
    internal static string Manual { get { return Pick("Вручну","Manual","Manuell","Ręcznie","Manuel","Manual"); } }
    internal static string Disabled { get { return Pick("Автоматичний режим вимкнено","Automatic mode is off","Automatik ist aus","Tryb automatyczny wyłączony","Mode automatique désactivé","Modo automático desactivado"); } }
    internal static string RestoreStatus { get { return Pick("Повернення","Restoring","Wiederherstellung","Przywracanie","Restauration","Restaurando"); } }
    internal static string Launching { get { return Pick("Запускаю Dolby Access для вибору профілю","Opening Dolby Access to select a profile","Dolby Access wird zur Profilwahl geöffnet","Otwieranie Dolby Access w celu wyboru profilu","Ouverture de Dolby Access pour choisir un profil","Abriendo Dolby Access para elegir un perfil"); } }
    internal static string Error { get { return Pick("Помилка • ","Error • ","Fehler • ","Błąd • ","Erreur • ","Error • "); } }
    internal static string Settings { get { return Pick("Налаштування…","Settings…","Einstellungen…","Ustawienia…","Paramètres…","Configuración…"); } }
    internal static string Automatic { get { return Pick("Автоматично","Automatic","Automatisch","Automatycznie","Automatique","Automático"); } }
    internal static string Exit { get { return Pick("Вийти","Exit","Beenden","Zakończ","Quitter","Salir"); } }
    internal static string InvalidExe { get { return Pick("Перевір назви програм. Порожні та повторні рядки не допускаються.","Enter a unique, valid app name in every row.","Gib in jeder Zeile einen gültigen, eindeutigen App-Namen ein.","W każdym wierszu wpisz poprawną, unikatową nazwę aplikacji.","Saisissez un nom d’application valide et unique par ligne.","Introduce un nombre de aplicación válido y único en cada fila."); } }
    internal static string MissingProfile { get { return Pick("Вибери профіль для кожного рядка.","Choose a profile for every row.","Wähle für jede Zeile ein Profil.","Wybierz profil w każdym wierszu.","Choisissez un profil pour chaque ligne.","Elige un perfil para cada fila."); } }
    internal static string Switch { get { return Pick("Автоматично перемикати профілі","Switch profiles automatically","Profile automatisch wechseln","Automatycznie przełączaj profile","Changer de profil automatiquement","Cambiar perfiles automáticamente"); } }
    internal static string Restore { get { return Pick("Повертати попередній профіль","Restore previous profile","Vorheriges Profil wiederherstellen","Przywracaj poprzedni profil","Rétablir le profil précédent","Restaurar el perfil anterior"); } }
    internal static string Steam { get { return Pick("Сканувати Steam при запуску й розпізнавати ігри за папкою","Scan Steam at startup and detect games by folder","Steam beim Start durchsuchen und Spiele am Ordner erkennen","Skanuj Steam przy uruchomieniu i rozpoznawaj gry po folderze","Analyser Steam au démarrage et détecter les jeux par dossier","Escanear Steam al iniciar y detectar juegos por carpeta"); } }
    internal static string Startup { get { return Pick("Запускати утиліту разом із Windows","Start with Windows","Mit Windows starten","Uruchamiaj z systemem Windows","Démarrer avec Windows","Iniciar con Windows"); } }
    internal static string Rules { get { return Pick("Правила програм","App rules","App-Regeln","Reguły aplikacji","Règles par application","Reglas por aplicación"); } }
    internal static string Delay { get { return Pick("Затримка, с","Delay (s)","Verzögerung (s)","Opóźnienie (s)","Délai (s)","Retardo (s)"); } }
    internal static string App { get { return Pick("Програма","Application","Anwendung","Aplikacja","Application","Aplicación"); } }
    internal static string Profile { get { return Pick("Профіль","Profile","Profil","Profil","Profil","Perfil"); } }
    internal static string Add { get { return Pick("Додати .exe…","Add .exe…",".exe hinzufügen…","Dodaj .exe…","Ajouter un .exe…","Añadir .exe…"); } }
    internal static string Files { get { return Pick("Програми Windows","Windows apps","Windows-Apps","Aplikacje Windows","Applications Windows","Aplicaciones de Windows"); } }
    internal static string NewRow { get { return Pick("Додати вручну","Add manually","Manuell hinzufügen","Dodaj ręcznie","Ajout manuel","Añadir a mano"); } }
    internal static string RemoveHint {get{return Pick("Видалити лише вибране правило","Remove only the selected rule","Nur die ausgewählte Regel entfernen","Usuń tylko wybraną regułę","Supprimer uniquement la règle sélectionnée","Eliminar solo la regla seleccionada");}}
    internal static string Remove { get { return Pick("Видалити","Remove","Entfernen","Usuń","Supprimer","Eliminar"); } }
    internal static string NoticeTitle { get { return Pick("Чому відкривається Dolby Access?","Why does Dolby Access open?","Warum öffnet sich Dolby Access?","Dlaczego otwiera się Dolby Access?","Pourquoi Dolby Access s’ouvre-t-il ?","¿Por qué se abre Dolby Access?"); } }
    internal static string Notice { get { return Pick(
        "Щоб змінити профіль, Atmos AutoSwitch може на кілька секунд відкрити Dolby Access. Це нормальна частина перемикання. Після успішної зміни профілю вікно автоматично закриється.",
        "Atmos AutoSwitch may open Dolby Access for a few seconds to switch profiles. This is expected. Once the switch succeeds, the window closes automatically.",
        "Zum Profilwechsel kann Atmos AutoSwitch Dolby Access für einige Sekunden öffnen. Das ist normal. Nach erfolgreichem Wechsel schließt sich das Fenster automatisch.",
        "Atmos AutoSwitch może na kilka sekund otworzyć Dolby Access, aby zmienić profil. To normalne. Po pomyślnej zmianie okno zamknie się automatycznie.",
        "Atmos AutoSwitch peut ouvrir Dolby Access quelques secondes pour changer de profil. C’est normal. Une fois le profil appliqué, la fenêtre se ferme automatiquement.",
        "Atmos AutoSwitch puede abrir Dolby Access durante unos segundos para cambiar de perfil. Es normal. Una vez aplicado el perfil, la ventana se cierra automáticamente."); } }
    internal static string AlreadyOpen { get { return Pick("Якщо Dolby Access уже відкрито, вікно залишиться відкритим.","If Dolby Access is already open, it stays open.","War Dolby Access bereits geöffnet, bleibt das Fenster offen.","Jeśli Dolby Access był już otwarty, pozostanie otwarty.","Si Dolby Access était déjà ouvert, il le restera.","Si Dolby Access ya estaba abierto, seguirá abierto."); } }
    internal static string Hint { get { return Pick(
        "Для зміни профілю Dolby Access відкриється на кілька секунд і закриється.",
        "Dolby Access opens for a few seconds to switch profiles, then closes.",
        "Zum Profilwechsel öffnet sich Dolby Access kurz und schließt sich wieder.",
        "Przy zmianie profilu Dolby Access otwiera się na kilka sekund i zamyka.",
        "Dolby Access s’ouvre quelques secondes pour changer de profil, puis se ferme.",
        "Dolby Access se abre unos segundos para cambiar de perfil y luego se cierra.")+"\n"+AlreadyOpen; } }
    internal static string Cancel { get { return Pick("Скасувати","Cancel","Abbrechen","Anuluj","Annuler","Cancelar"); } }
    internal static string Save { get { return Pick("Зберегти","Save","Speichern","Zapisz","Enregistrer","Guardar"); } }
    internal static string Game { get { return Pick("Ігри","Game","Spiel","Gry","Jeu","Juego"); } }
    internal static string Movie { get { return Pick("Кіно","Movie","Film","Film","Cinéma","Cine"); } }
    internal static string Music { get { return Pick("Музика","Music","Musik","Muzyka","Musique","Música"); } }
    internal static string Voice { get { return Pick("Голос","Voice","Stimme","Głos","Voix","Voz"); } }
    internal static string Custom1 { get { return Pick("Власний 1","Custom 1","Benutzerdefiniert 1","Własny 1","Personnalisé 1","Personalizado 1"); } }
    internal static string Custom2 { get { return Pick("Власний 2","Custom 2","Benutzerdefiniert 2","Własny 2","Personnalisé 2","Personalizado 2"); } }
    internal static string Custom3 { get { return Pick("Власний 3","Custom 3","Benutzerdefiniert 3","Własny 3","Personnalisé 3","Personalizado 3"); } }
    internal static string LaunchFailed { get { return Pick("Не вдалося запустити Dolby Access.","Could not start Dolby Access.","Dolby Access konnte nicht gestartet werden.","Nie udało się uruchomić Dolby Access.","Impossible de démarrer Dolby Access.","No se pudo iniciar Dolby Access."); } }
    internal static string Timeout { get { return Pick("Dolby Access не відкрився вчасно.","Dolby Access took too long to open.","Dolby Access hat zu lange zum Öffnen gebraucht.","Przekroczono czas otwierania Dolby Access.","Dolby Access a mis trop de temps à s’ouvrir.","Dolby Access tardó demasiado en abrirse."); } }
    internal static string Changed { get { return Pick("Вікно Dolby Access змінилося.","The Dolby Access window changed.","Das Dolby Access-Fenster hat sich geändert.","Okno Dolby Access uległo zmianie.","La fenêtre Dolby Access a changé.","Cambió la ventana de Dolby Access."); } }
    internal static string NoProfiles { get { return Pick("Dolby Access не показав профілі. Перевір вкладку налаштувань.","No profiles found. Check Settings in Dolby Access.","Keine Profile gefunden. Prüfe die Dolby Access-Einstellungen.","Brak profili. Sprawdź ustawienia Dolby Access.","Aucun profil trouvé. Vérifiez les paramètres de Dolby Access.","No hay perfiles. Revisa la configuración de Dolby Access."); } }
    internal static string Unavailable { get { return Pick("Профіль недоступний у Dolby Access.","Profile unavailable in Dolby Access.","Profil in Dolby Access nicht verfügbar.","Profil niedostępny w Dolby Access.","Profil indisponible dans Dolby Access.","Perfil no disponible en Dolby Access."); } }
    internal static string Unconfirmed { get { return Pick("Dolby Access не підтвердив перемикання.","Dolby Access did not confirm the switch.","Dolby Access hat den Wechsel nicht bestätigt.","Dolby Access nie potwierdził zmiany.","Dolby Access n’a pas confirmé le changement.","Dolby Access no confirmó el cambio."); } }
    internal static string LeftOpen { get { return Pick("Windows залишила Dolby Access відкритим.","Windows left Dolby Access open.","Windows hat Dolby Access offen gelassen.","System Windows nie zamknął Dolby Access.","Windows a laissé Dolby Access ouvert.","Windows dejó Dolby Access abierto."); } }
    internal static string Language { get { return Pick("Мова","Language","Sprache","Język","Langue","Idioma"); } }
    internal static string System { get { return Pick("Як у Windows","Use Windows language","Windows-Sprache","Język systemu Windows","Langue de Windows","Idioma de Windows"); } }
    internal static string Pause {get{return Pick("Пауза","Pause","Pause","Wstrzymaj","Pause","Pausa");}}
    internal static string Resume {get{return Pick("Продовжити","Resume","Fortsetzen","Wznów","Reprendre","Reanudar");}}
    internal static string Quarter {get{return Pick("На 15 хвилин","15 minutes","15 Minuten","15 minut","15 minutes","15 minutos");}}
    internal static string Hour {get{return Pick("На годину","1 hour","1 Stunde","1 godzina","1 heure","1 hora");}}
    internal static string UntilExit {get{return Pick("До закриття програми","Until app closes","Bis App-Ende","Do zamknięcia aplikacji","Jusqu’à la fermeture","Hasta cerrar la aplicación");}}
    internal static string UntilRestart {get{return Pick("До перезапуску утиліти","Until utility restarts","Bis zum Neustart","Do restartu narzędzia","Jusqu’au redémarrage","Hasta reiniciar la utilidad");}}
    internal static string ChangedOutput {get{return Pick("Змінено аудіовихід","Audio output changed","Audioausgabe geändert","Zmieniono wyjście audio","Sortie audio modifiée","Salida de audio cambiada");}}
    internal static string Updates {get{return Pick("Перевірити оновлення","Check for updates","Updates suchen","Sprawdź aktualizacje","Vérifier les mises à jour","Buscar actualizaciones");}}
    internal static string Checking {get{return Pick("Перевірка…","Checking…","Prüfung…","Sprawdzanie…","Vérification…","Comprobando…");}}
    internal static string Latest {get{return Pick("Встановлено останню версію.","You’re up to date.","Die App ist aktuell.","Masz najnowszą wersję.","L’application est à jour.","Ya tienes la última versión.");}}
    internal static string Upgrade {get{return Pick("Завантажити оновлення з GitHub і перезапустити утиліту? Незбережені зміни буде втрачено.","Download from GitHub and restart? Unsaved edits will be lost.","Von GitHub laden und neu starten? Ungespeicherte Änderungen gehen verloren.","Pobrać z GitHub i uruchomić ponownie? Niezapisane zmiany zostaną utracone.","Télécharger depuis GitHub et redémarrer ? Les modifications non enregistrées seront perdues.","¿Descargar de GitHub y reiniciar? Se perderán los cambios sin guardar.");}}
    internal static string UpdateError {get{return Pick("Не вдалося оновити. Спробуй ще раз або відкрий GitHub.","Update failed. Retry or visit GitHub.","Update fehlgeschlagen. Erneut versuchen oder GitHub öffnen.","Błąd aktualizacji. Spróbuj ponownie lub odwiedź GitHub.","Échec de la mise à jour. Réessayez ou consultez GitHub.","Error de actualización. Vuelve a intentarlo o visita GitHub.");}}
    internal static string Daily {get{return Pick("Щоденна перевірка оновлень","Check daily for updates","Täglich nach Updates suchen","Codziennie sprawdzaj aktualizacje","Vérifier chaque jour","Buscar actualizaciones a diario");}}
    internal static string Installing {get{return Pick("Оновлення…","Updating…","Aktualisierung…","Aktualizowanie…","Mise à jour…","Actualizando…");}}
}
