# Pegasus Cursor

<p align="center">
  <img src="assets/icon.png" width="96" alt="Icone do Pegasus Cursor">
</p>

<p align="center">
  O cursor do <a href="https://github.com/DaviSanttos/easyWork">EasyWork</a>, agora em todo o Windows.
</p>

<p align="center">
  <img src="assets/screenshot.png" width="468" alt="Janela de configuracao do Pegasus Cursor">
</p>

## O que e

O **Pegasus Cursor** deixa a seta do Windows com a asa do Pegasus, em qualquer
programa. Fica rodando na bandeja do sistema e tem uma janela de configuracao
para escolher a cor, ligar o **Rainbow Mode** e ajustar a velocidade.

Nao e um mouse virtual nem um programa separado por aplicativo: ele troca o
cursor de seta do sistema inteiro, do jeito que os apps de cursor personalizado
fazem.

## Recursos

- Cursor do Pegasus em todo o Windows (seta padrao).
- Cor solida ou **Rainbow Mode** girando pelo espectro.
- Velocidade do Rainbow ajustavel (5 a 240 graus por segundo).
- Preview ao vivo na janela de configuracao.
- Inicia junto com o Windows (opcional).
- Restaura o cursor original ao sair (opcional, ligado por padrao).
- Uma instancia so: abrir de novo apenas traz a janela para a frente.
- Sem instalador, sem admin, sem dependencias externas.
- Configuracao em `%APPDATA%\PegasusCursor\config.json`.

## Baixar

Pegue o `PegasusCursor.exe` mais recente na pagina de
[releases](../../releases). O arquivo e um executavel unico: e so dar dois
cliques. O Windows pode mostrar o aviso do SmartScreen por ser um app sem
assinatura; use _Mais informacoes_ e _Executar assim mesmo_.

## Usar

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

Se o app estiver aberto e voce executar o `.exe` de novo, ele nao cria uma
segunda copia: so abre a janela da instancia que ja esta rodando. Para encerrar
pela linha de comando, use `PegasusCursor.exe --quit`.

### Configuracao

```json
{
  "enabled": true,
  "color": "#e6edf3",
  "rainbow": true,
  "rainbowSpeed": 30,
  "startWithWindows": false,
  "restoreOnExit": true
}
```

O arquivo fica em `%APPDATA%\PegasusCursor\config.json`. Mudancas feitas pela
janela sao salvas automaticamente.

## Como funciona

- A arte e o PNG 64x64 do modulo `pegasus-cursor` do EasyWork.
- O app desenha a arte no tamanho de cursor do sistema e pinta somente os pixels
  opacos com a cor escolhida (o mesmo efeito do `source-in` do canvas).
- O hot spot fica em `(3, 3)`, proporcional ao original de 32 px.
- A seta do sistema e trocada com `SetSystemCursor(OCR_NORMAL)`.
- O Rainbow usa o mesmo calculo do EasyWork: passo de 150 ms, 30 graus por
  segundo, HSL com saturacao 90% e luminosidade 62%.
- Ao sair, `SystemParametersInfo(SPI_SETCURSORS)` recarrega o esquema de
  cursores do Windows.

O app e um .NET 10 WinForms. Nao precisa de runtime instalado na versao
publicada (self-contained), nao pede elevacao e nao instala nada.

### Limitacoes

- Windows 10/11 apenas.
- Substitui a seta. Cursor de texto, mao, redimensionamento e afins continuam
  os nativos do Windows.
- Jogos em fullscreen exclusivo (ou com cursor proprio) podem ignorar o cursor
  do sistema.
- A tela de login e o UAC ficam com o cursor padrao.
- Em maquinas com o cursor do sistema desligado por politica de grupo, o app
  nao consegue aplicar.

## Desenvolver

Precisa do [.NET SDK 10](https://dotnet.microsoft.com/download).

```powershell
# rodar direto
dotnet run --project src/PegasusCursor

# gerar o executavel unico em artifacts/
powershell -ExecutionPolicy Bypass -File build.ps1
```

O `build.ps1` publica self-contained para `win-x64` com `PublishSingleFile`.
Para gerar so o executavel dependente do runtime:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -FrameworkDependent
```

### Diagnostico

```powershell
# aplica uma cor, confere o HICON/set e restaura; sai com 0 se tudo passou
PegasusCursor.exe --self-test

# gera um PNG da arte colorida (util para docs)
PegasusCursor.exe --render preview.png --color "#58a6ff" --size 256
```

### Estrutura

```
src/PegasusCursor/
  Program.cs          entrada, instancia unica e IPC
  TrayApp.cs          icone da bandeja, menu e ciclo de vida
  CursorEngine.cs     aplica a cor e anima o Rainbow
  NativeMethods.cs    SetSystemCursor, CreateIconIndirect, DIB e restore
  PegasusArt.cs       carrega o PNG e gera as versoes coloridas
  AppConfig.cs        preferencias e HSL
  MainForm.cs         janela de configuracao
  Ui/                 controles desenhados a mao
  Resources/          arte e icone
tools/make_icon.py    gera o .ico a partir da arte
```

## Creditos

- Arte original e ideia do cursor: [EasyWork](https://github.com/DaviSanttos/easyWork),
  licenca MIT. Veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
- Codigo deste app: MIT, veja [LICENSE](LICENSE).

Projeto independente, sem vinculo oficial com o EasyWork.
