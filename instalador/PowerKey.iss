; Instalador do POWER KEY (Inno Setup 6). Instala só para o usuário atual, sem administrador.
; Gere antes o dist\PowerKey.exe e depois rode: ISCC instalador\PowerKey.iss
; /DTeste cria uma versão com outro nome, para testar sem mexer na instalação de verdade.
#ifdef Teste
  #define Nome "POWER KEY Teste"
  #define Id "PowerKeyTeste"
  #define Saida "PowerKey-Teste"
#else
  #define Nome "POWER KEY"
  #define Id "PowerKey"
#endif
#define Exe "..\dist\PowerKey.exe"
#define Versao GetVersionNumbersString(Exe)
#define VersaoCurta Copy(Versao, 1, RPos(".", Versao) - 1)
#ifndef Saida
  #define Saida "PowerKey-Instalador-" + VersaoCurta
#endif

[Setup]
AppId={#Id}
AppName={#Nome}
AppVersion={#VersaoCurta}
AppVerName={#Nome} {#VersaoCurta}
AppPublisher=Thiago4njos
AppPublisherURL=https://github.com/Thiago4njos/power-key
VersionInfoVersion={#Versao}
DefaultDirName={localappdata}\Programs\{#Id}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename={#Saida}
SetupIconFile=..\src\PowerKey\Tray\PowerKey.ico
UninstallDisplayIcon={app}\PowerKey.exe
UninstallDisplayName={#Nome}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
#ifndef Teste
; O mesmo mutex que o app usa: pede para fechá-lo antes de atualizar ou desinstalar.
AppMutex=PowerKey.SingleInstance
#endif

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "autostart"; Description: "Iniciar o {#Nome} com o Windows"
Name: "desktop"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#Nome}"; Filename: "{app}\PowerKey.exe"
Name: "{userdesktop}\{#Nome}"; Filename: "{app}\PowerKey.exe"; Tasks: desktop

[Registry]
; Mesmo valor que o menu "Iniciar com o Windows" do app grava. Sempre removido ao desinstalar.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#Id}"; ValueData: """{app}\PowerKey.exe"""; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#Id}"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\PowerKey.exe"; Description: "{cm:LaunchProgram,{#Nome}}"; Flags: nowait postinstall skipifsilent
