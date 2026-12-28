using System;
using System.Globalization;
using Microsoft.Win32;

namespace MouseGuard
{
    // One executable contains all supported languages. "auto" follows Windows.
    internal static class Words
    {
        private const string Key = @"HKEY_CURRENT_USER\Software\MouseGuard";
        internal static readonly string[] Codes = { "auto", "en", "ru", "es" };
        internal static string[] Names { get { return new [] { Automatic, "English", "Русский", "Español" }; } }
        internal static int Choice { get; private set; }
        private static string active = "en";
        internal static string Resolve(string preference, string systemLanguage)
        {
            string code = preference == "auto" ? systemLanguage : preference;
            return code == "ru" || code == "es" ? code : "en";
        }
        internal static void Load()
        {
            string saved = "auto";
            try { saved = Registry.GetValue(Key, "Language", "auto") as string; }
            catch (Exception) { /* Use the system language if settings are inaccessible. */ }
            Select(Math.Max(0, Array.IndexOf(Codes, saved)), false);
        }
        internal static void Select(int choice, bool persist)
        {
            if (choice < 0 || choice >= Codes.Length) throw new ArgumentOutOfRangeException("choice");
            if (persist) Registry.SetValue(Key, "Language", Codes[choice], RegistryValueKind.String);
            Choice = choice;
            active = Resolve(Codes[choice], CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        }
        private static string Pick(string en, string ru, string es)
        {
            return active == "ru" ? ru : active == "es" ? es : en;
        }

        internal static string Title { get { return Pick("MouseGuard", "Свободный курсор", "MouseGuard"); } }
        internal static string Collision { get { return Pick("A different MouseGuard startup entry already exists.", "В автозагрузке уже есть другая программа с именем MouseGuard.", "Ya hay otro programa llamado MouseGuard en el inicio de Windows."); } }
        internal static string NoAction { get { return Pick("No corrections so far", "Пока вмешательств не было", "Sin correcciones por ahora"); } }
        internal static string Connected { get { return Pick("Mouse connected", "Мышь подключена", "Ratón conectado"); } }
        internal static string Disconnected { get { return Pick("Mouse disconnected", "Windows отключила мышь", "Ratón desconectado"); } }
        internal static string AutoFreed { get { return Pick("Cursor restriction removed", "Снято ограничение курсора", "Se ha quitado el límite del cursor"); } }
        internal static string Retry { get { return Pick("Still restricted. Checking again…", "Ограничение не снято, повторяю проверку", "El límite sigue activo. Volviendo a comprobar…"); } }
        internal static string Nudged { get { return Pick("Cursor moved in the direction of the mouse", "Курсор сдвинут по направлению движения", "Cursor desplazado en la dirección del ratón"); } }
        internal static string Denied { get { return Pick("Windows could not release the cursor", "Windows не разрешила снять ограничение", "Windows no pudo liberar el cursor"); } }
        internal static string ManualFreed { get { return Pick("Cursor released manually", "Ограничение снято вручную", "Cursor liberado manualmente"); } }
        internal static string AlreadyFree { get { return Pick("No Windows cursor restriction found", "Сейчас ограничений Windows нет", "Windows no limita el cursor"); } }
        internal static string Paused { get { return Pick("Protection paused", "Защита на паузе", "Protección en pausa"); } }
        internal static string Waiting { get { return Pick("Waiting for the desktop", "Ожидаю рабочий стол", "Esperando el escritorio"); } }
        internal static string Rechecking { get { return Pick("Checking again", "Повторяю проверку", "Comprobando de nuevo"); } }
        internal static string Captured { get { return Pick("App has the cursor", "Захват в приложении", "Cursor en uso por una aplicación"); } }
        internal static string Basic { get { return Pick("Boundary checks only", "Только контроль границ", "Solo control de límites"); } }
        internal static string Active { get { return Pick("Protection active", "Защита работает", "Protección activa"); } }
        internal static string Release { get { return Pick("Release cursor", "Освободить курсор", "Liberar cursor"); } }
        internal static string MenuPause { get { return Pick("Pause protection", "Приостановить защиту", "Pausar protección"); } }
        internal static string MenuResume { get { return Pick("Resume protection", "Возобновить защиту", "Reanudar protección"); } }
        internal static string Assist { get { return Pick("Help with a stuck pointer", "Помогать при залипании", "Ayudar si se atasca el cursor"); } }
        internal static string Startup { get { return Pick("Start when I sign in to Windows", "Запускать при входе в Windows", "Iniciar al entrar en Windows"); } }
        internal static string Exit { get { return Pick("Exit", "Выход", "Salir"); } }
        internal static string Settings { get { return Pick("Mouse settings", "Параметры мыши", "Ajustes del ratón"); } }
        internal static string Login { get { return Pick("Startup", "Автозагрузка", "Inicio"); } }
        internal static string Releases { get { return Pick("Limits removed", "Снято ограничений", "Límites eliminados"); } }
        internal static string Moves { get { return Pick("Pointer nudges", "Сдвигов курсора", "Ajustes del cursor"); } }
        internal static string Disconnects { get { return Pick("Disconnections", "Отключений мыши", "Desconexiones"); } }
        internal static string AssistDetails { get { return Pick("Nudge the pointer if it stalls inside the screen", "Помогать при залипании внутри экрана", "Mover el cursor si se atasca dentro de la pantalla"); } }
        internal static string Pause { get { return Pick("Pause", "Пауза", "Pausar"); } }
        internal static string Resume { get { return Pick("Resume", "Продолжить", "Reanudar"); } }
        internal static string Footer { get { return Pick("Closing this window keeps MouseGuard in the tray.", "При закрытии окна программа останется в трее.", "Al cerrar la ventana, MouseGuard seguirá en la bandeja."); } }
        internal static string Disabled { get { return Pick("Checks paused", "Проверка отключена", "Control en pausa"); } }
        internal static string Idle { get { return Pick("Waiting", "Ожидание", "En espera"); } }
        internal static string Restricted { get { return Pick("Cursor restricted", "Курсор ограничен", "Cursor limitado"); } }
        internal static string Free { get { return Pick("No restrictions", "Ограничений нет", "Sin límites"); } }
        internal static string Since { get { return Pick("Since", "С", "Desde"); } }
        internal static string AssistOff { get { return Pick("Automatic help is off", "Автоматическая помощь выключена", "Ayuda automática desactivada"); } }
        internal static string NoSignal { get { return Pick("Motion data unavailable", "Нет данных о движении", "No hay datos de movimiento"); } }
        internal static string Test { get { return Pick("Move your mouse to test it", "Подвигайте мышью для проверки", "Mueve el ratón para probarlo"); } }
        internal static string Signal { get { return Pick("Mouse movement detected", "Мышь передаёт движение", "Movimiento detectado"); } }
        internal static string Seconds { get { return Pick("Last movement {0} s ago", "Последнее движение {0} сек. назад", "Último movimiento hace {0} s"); } }
        internal static string Minutes { get { return Pick("Last movement {0} min ago", "Последнее движение {0} мин. назад", "Último movimiento hace {0} min"); } }
        internal static string ManualHelp { get { return Pick("You can still release the cursor using the button below or the keyboard shortcut.", "Кнопка внизу и горячая клавиша по-прежнему снимают ограничение вручную.", "Puedes liberar el cursor con el botón de abajo o con el atajo de teclado."); } }
        internal static string CaptureHelp { get { return Pick("Checks wait while dragging, using full screen or hiding the pointer.", "При перетаскивании, в полноэкранном режиме или со скрытым курсором защита ждёт.", "La ayuda espera si arrastras, usas pantalla completa o el cursor está oculto."); } }
        internal static string BasicHelp { get { return Pick("Boundary checks are active. Mouse movement data is temporarily unavailable.", "Проверка границ продолжается. Получение движений временно недоступно.", "El control de límites sigue activo. Los datos de movimiento no están disponibles."); } }
        internal static string SignalHelp { get { return Pick("If moving the mouse gives no signal here, check the battery and the USB receiver.", "Если вы двигаете мышь, а сигнал не появляется, проверьте батарейку и USB-приёмник.", "Si mueves el ratón y no hay señal, comprueba la pila y el receptor USB."); } }
        internal static string Language { get { return Pick("Language", "Язык", "Idioma"); } }
        internal static string Automatic { get { return Pick("Windows default", "Как в Windows", "Idioma de Windows"); } }
        internal static string License { get { return Pick("MIT license", "Лицензия MIT", "Licencia MIT"); } }
    }
}
