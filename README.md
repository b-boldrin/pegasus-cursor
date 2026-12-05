# Pegasus Cursor

<p align="center">
  <img src="assets/icon.png" width="96" alt="Icone do Pegasus Cursor">
</p>

<p align="center">
  O cursor do <a href="https://github.com/DaviSanttos/easyWork">EasyWork</a>, agora no Windows e no Linux.
</p>

<p align="center">
  <img src="assets/screenshot.png" width="380" alt="Janela de configuracao no Windows">
  <img src="assets/screenshot-linux.png" width="380" alt="Janela de configuracao no Linux">
</p>

## O que e

Deixa a seta do sistema com a asa do Pegasus em qualquer programa. Tem uma
janela de configuracao para escolher a cor, ligar o **Rainbow Mode** (no
Windows) e manter o cursor ativo entre sessoes.

Nao e um mouse virtual nem um overlay por cima da tela: o programa troca o
cursor de seta do sistema, do jeito que os apps de cursor personalizado fazem.

- **Windows**: app de bandeja que aplica o cursor o tempo todo e anima o
  Rainbow em tempo real.
- **Linux**: instala um tema Xcursor colorido, aplica no desktop e deixa o tema
  valendo mesmo depois de fechar a janela. O tema de cursor do Linux e estatico,
  entao o Rainbow ao vivo fica so no Windows.

## Recursos

| Recurso | Windows | Linux |
| --- | --- | --- |
| Cursor do Pegasus na seta do sistema | Sim | Sim |
| Cor solida escolhida no app | Sim | Sim |
| Rainbow Mode ao vivo | Sim | Nao (Xcursor e estatico) |
| Preview na janela | Sim | Sim |
| Iniciar com o sistema | Sim (registro do Windows) | Sim (autostart `.desktop`) |
| Restaurar o cursor anterior ao sair | Sim | Sim |
| Bandeja do sistema | Sim | Nao precisa |
| Sem instalador e sem admin | Sim | Sim |

## Baixar

Na pagina de [releases](../../releases):

- `PegasusCursor-win-x64.zip`: extraia e rode `PegasusCursor.exe`.
- `PegasusCursor-linux-x64.tar.gz`: extraia, rode `chmod +x PegasusCursor` e
  execute `./PegasusCursor`.

O Windows pode mostrar o aviso do SmartScreen por ser um app sem assinatura:
use _Mais informacoes_ e _Executar assim mesmo_.

## Usar no Windows

1. Abra o `PegasusCursor.exe`. Ele vai direto para a bandeja, perto do relogio.
2. De dois cliques no icone (ou use o menu com o botao direito) para abrir as
   configuracoes.
3. Escolha a cor, o Rainbow Mode e a velocidade. Tudo aplica na hora.

| Acao | Resultado |
| --- | --- |
| Fechar a janela (X) | Continua rodando na bandeja |
| Duplo clique no icone | Abre as configuracoes |
| Menu da bandeja | Ativar, Rainbow Mode, configuracoes, restaurar, sair |
| `Sair` | Encerra e restaura o cursor (se a opcao estiver ligada) |

Abrir o `.exe` de novo nao cria uma segunda copia: so traz a janela da
instancia que ja esta rodando. Para encerrar pela linha de comando, use
`PegasusCursor.exe --quit`.

## Usar no Linux

1. Extraia o binario e execute `./PegasusCursor`.
2. Escolha a cor e deixe "Aplicar o cursor do Pegasus" ligado.
3. Se quiser, ligue "Iniciar com o sistema" para reaplicar o tema a cada login.

Nao precisa deixar o app aberto: o tema fica instalado no desktop. Fechar a
janela nao desliga o cursor (a menos que "Restaurar ao sair" esteja ligado).

O app instala o tema em `~/.local/share/icons/PegasusCursor-1` e
`PegasusCursor-2` (dois nomes alternados para forcar o desktop a recarregar
quando a cor muda) e troca o tema ativo por um destes caminhos:

| Desktop | Como aplica |
| --- | --- |
| GNOME, Unity, Budgie, Pantheon | `gsettings org.gnome.desktop.interface cursor-theme` |
| Cinnamon | `gsettings org.cinnamon.desktop.interface cursor-theme` |
| MATE | `gsettings org.mate.peripherals-mouse cursor-theme` |
| KDE Plasma | `plasma-apply-cursortheme` (ou `kwriteconfig`) |
| XFCE | `xfconf-query` em `/Gtk/CursorThemeName` |

Se o seu desktop nao aplicar automaticamente, abra as configuracoes de cursor
do sistema e escolha `PegasusCursor-1`. O tema ja esta instalado.

Funciona em X11 e em Wayland (pelo XWayland, no caso do app). Os cursores
herdam o tema anterior, entao texto, mao e redimensionamento continuam
nativos. Em Flatpak/Snap, o tema do sistema pode nao ser lido dependendo do
sandbox.

### Linha de comando (Linux)

```bash
# aplica a cor salva (usado pelo autostart)
./PegasusCursor --apply

# volta ao tema anterior
./PegasusCursor --restore

# gera um tema Xcursor avulso, sem aplicar
./PegasusCursor --generate-theme /tmp/pegasus --color "#58a6ff"

# valida o formato Xcursor gerado
./PegasusCursor --self-test
```

## Configuracao

Windows: `%APPDATA%\PegasusCursor\config.json`  
Linux: `~/.config/PegasusCursor/config.json`

```json
{
  "enabled": true,
  "color": "#e6edf3",
  "rainbow": true,
  "rainbowSpeed": 30,
  "startWithSystem": false,
  "restoreOnExit": true
}
```

O `enabled` e a cor sao compartilhados pelo app de cada plataforma. No Linux,
`rainbow` e ignorado e `restoreOnExit` comeca desligado para o tema continuar
valendo depois de fechar.

## Como funciona

**Windows**

- A arte e o PNG 64x64 do modulo `pegasus-cursor` do EasyWork.
- O app desenha a arte no tamanho do cursor do sistema e pinta somente os
  pixels opacos com a cor escolhida (o mesmo efeito do `source-in` do canvas).
- O hot spot fica em `(3, 3)`, proporcional ao original de 32 px.
- A seta do sistema e trocada com `SetSystemCursor(OCR_NORMAL)`.
- O Rainbow usa o mesmo calculo do EasyWork: passo de 150 ms, 30 graus por
  segundo, HSL com saturacao 90% e luminosidade 62%.
- Ao sair, `SystemParametersInfo(SPI_SETCURSORS)` recarrega o esquema de
  cursores do Windows.

**Linux**

- Gera um tema Xcursor com imagens de 24, 32, 48 e 64 px, ARGB
  premultiplicado e hot spot proporcional.
- Instala `cursors/left_ptr` (e os aliases `default`, `arrow`,
  `top_left_arrow`) com `Inherits=<tema anterior>`.
- Troca o tema pelo comando do desktop. O tema anterior fica salvo em
  `~/.config/PegasusCursor/linux-state.json` para o botao "Restaurar".
- Alterna entre `PegasusCursor-1` e `PegasusCursor-2` para forcar o recarregamento
  do cursor quando a cor muda.

## Limitacoes

- Windows 10/11 e Linux (X11 ou Wayland). macOS nao e suportado.
- No Linux o tema de cursor e estatico: o Rainbow ao vivo e exclusivo do
  Windows.
- A tela de login, o UAC e jogos em fullscreen exclusivo usam o cursor padrao.
- Alguns desktops so recarregam o tema depois de sair e entrar de novo; nesse
  caso o app avisa e o tema pode ser selecionado manualmente.

## Desenvolver

Precisa do [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
# Windows (WinForms)
dotnet run --project src/PegasusCursor

# Linux (Avalonia)
dotnet run --project src/PegasusCursor.Linux
```

Gerar os binarios:

```powershell
# Windows: artifacts/PegasusCursor.exe
powershell -ExecutionPolicy Bypass -File build.ps1
```

```bash
# Linux: artifacts/linux-x64/PegasusCursor
./build.sh
```

### Diagnostico

```powershell
# Windows: aplica uma cor, confere HICON/SetSystemCursor e restaura
PegasusCursor.exe --self-test

# Windows: gera um PNG da arte colorida
PegasusCursor.exe --render preview.png --color "#58a6ff" --size 256
```

```bash
# Linux: valida o arquivo Xcursor gerado
./PegasusCursor --self-test
```

### Estrutura

```
src/
  PegasusCursor.Core/      configuracao, cores e HSL compartilhados
  PegasusCursor/           app do Windows (WinForms + bandeja)
  PegasusCursor.Linux/     app do Linux (Avalonia + Xcursor)
assets/                    arte, icones e screenshots
tools/make_icon.py         gera o .ico a partir da arte (requer Pillow)
.github/workflows/         build e releases automaticas
```

Releases: todo push na `main` atualiza a release `latest` (pre-release), e tags
`v*` criam releases versionadas, ambas com os binarios de Windows e Linux.

## Creditos

- Arte original e ideia do cursor: [EasyWork](https://github.com/DaviSanttos/easyWork),
  licenca MIT. Veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
- Codigo deste app: MIT, veja [LICENSE](LICENSE).

Projeto independente, sem vinculo oficial com o EasyWork.
