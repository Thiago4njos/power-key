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
; Nome do programa instalado. O de teste é outro, para nunca fechar o POWER KEY de verdade.
#define Programa Id + ".exe"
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
; Caminho clássico: boas-vindas, pasta, opções, instalar, concluir.
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=yes
DisableReadyPage=yes
; O próprio instalador fecha o app antes de copiar (veja [Code]).
CloseApplications=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename={#Saida}
SetupIconFile=..\src\PowerKey\Tray\PowerKey.ico
UninstallDisplayIcon={app}\{#Programa}
UninstallDisplayName={#Nome}
WizardStyle=modern
WizardImageFile=imagens\lateral-1x.png,imagens\lateral-2x.png
WizardSmallImageFile=imagens\icone-1x.png,imagens\icone-2x.png
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
WelcomeLabel1=Bem-vindo ao [name]
WelcomeLabel2=Segure uma letra no teclado e escolha o acento, como no Mac.%n%nA instalação leva menos de um minuto e não precisa de administrador.
ClickNext=Clique em Avançar para continuar ou em Cancelar para sair.
WizardSelectDir=Pasta de instalação
SelectDirDesc=Onde o [name] deve ficar?
SelectDirLabel3=O [name] será instalado nesta pasta:
SelectDirBrowseLabel=Pode deixar como está e clicar em Avançar. Para usar outra pasta, clique em Procurar.
WizardSelectTasks=Opções
SelectTasksDesc=Como você quer usar o [name]?
SelectTasksLabel2=Marque o que quiser e clique em Instalar.
FinishedHeadingLabel=Tudo pronto!
FinishedLabel=O [name] foi instalado.%n%nPara testar, abra qualquer programa e segure a letra A. O painel de acentos aparece, e você escolhe com um número, as setas ou o mouse.%n%nO ícone azul com ã fica ao lado do relógio, talvez dentro da setinha ^.
FinishedLabelNoIcons=O [name] foi instalado.
ClickFinish=Clique em Concluir para sair.

[Tasks]
Name: "autostart"; Description: "Abrir o {#Nome} junto com o Windows (recomendado)"
Name: "desktop"; Description: "Criar um atalho na área de trabalho"

[Files]
Source: "{#Exe}"; DestDir: "{app}"; DestName: "{#Programa}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#Nome}"; Filename: "{app}\{#Programa}"
Name: "{userdesktop}\{#Nome}"; Filename: "{app}\{#Programa}"; Tasks: desktop

[Registry]
; Mesmo valor que o menu "Iniciar com o Windows" do app grava. Sempre removido ao desinstalar.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#Id}"; ValueData: """{app}\{#Programa}"""; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#Id}"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#Programa}"; Description: "Abrir o {#Nome} agora"; Flags: nowait postinstall skipifsilent

[Code]
{ Fecha o app, se estiver aberto, para não pedir isso a quem está instalando. As preferências já estão salvas. }
procedure FecharApp;
var
  Codigo: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM {#Programa}', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
  if Codigo = 0 then
    Sleep(700);
end;

{ Sem a tela de resumo, a de opções é a última antes de instalar. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpSelectTasks then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  FecharApp;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    FecharApp;
end;
