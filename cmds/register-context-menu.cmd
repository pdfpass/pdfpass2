@echo off
setlocal DisableDelayedExpansion

set "EXT=pdf"
set "ACTION=PDFPass2.PDF"
set "MENU_TEXT=Open in PDFPass 2"
if not "%~1"=="" set "MENU_TEXT=%~1"
set "EXE_FILE=%~dp0PDFPass2.exe"
set "VERB_KEY=HKCU\Software\Classes\SystemFileAssociations\.%EXT%\shell\%ACTION%"
set "APP_KEY=HKCU\Software\Classes\Applications\PDFPass2.exe"
set "OPENWITH_KEY=HKCU\Software\Classes\.%EXT%\OpenWithList\PDFPass2.exe"

rem Classic Explorer context menu verb (Windows 10 and Windows 11 "Show more options")
REG ADD "%VERB_KEY%" /f /ve /d "%MENU_TEXT%" || exit /b 1
REG ADD "%VERB_KEY%" /f /v Icon /d "\"%EXE_FILE%\",0" || exit /b 1
REG ADD "%VERB_KEY%\command" /f /ve /d "\"%EXE_FILE%\" -i \"%%1\"" || exit /b 1

rem Windows 11 top-level "Open with" registration
REG ADD "%APP_KEY%" /f /v FriendlyAppName /d "PDFPass 2" || exit /b 1
REG ADD "%APP_KEY%\DefaultIcon" /f /ve /d "\"%EXE_FILE%\",0" || exit /b 1
REG ADD "%APP_KEY%\SupportedTypes" /f /v ".%EXT%" /d "" || exit /b 1
REG ADD "%APP_KEY%\shell\open" /f /v FriendlyAppName /d "PDFPass 2" || exit /b 1
REG ADD "%APP_KEY%\shell\open\command" /f /ve /d "\"%EXE_FILE%\" -i \"%%1\"" || exit /b 1
REG ADD "%OPENWITH_KEY%" /f || exit /b 1
