# Aura Desk

Papéis de parede animados para Windows e Android. Funciona sem Wallpaper Engine e sem conta Steam.

**[Baixar para Windows x64](https://github.com/GABRIELMSORENSEN/AuraDesk/releases/download/v1.0.0/AuraDesk-Windows-x64.zip)** · **[Baixar APK Android](https://github.com/GABRIELMSORENSEN/AuraDesk/releases/download/android-v1.0.0/AuraDesk-Android.apk)** · [Versões e downloads](https://github.com/GABRIELMSORENSEN/AuraDesk/releases)

![Biblioteca do Aura Desk com as quatro paisagens originais](images/windows.png)

## Primeiros passos no Windows

1. Extraia o ZIP inteiro em uma pasta permanente e abra `AuraDesk.exe`. Mantenha as DLLs ao lado dele.
2. Escolha uma das quatro paisagens, importe uma foto, GIF, HTML ou vídeo ou arraste o arquivo para a biblioteca.
3. Clique em **Estúdio** e ajuste partículas, brilho, escala, espelhamento, velocidade, parallax, cor, relógio e visualizador de áudio. Cada item guarda seus próprios ajustes.
4. Selecione **Salvar cena e aplicar**. A opção **Iniciar com o Windows** registra o aplicativo no login do seu usuário.

<p align="center"><img src="images/studio.png" width="430" alt="Estúdio de efeitos com prévia da paisagem"></p>

## Controles

- Clique com o botão direito na capa para favoritar, incluir na playlist, localizar a pasta ou remover uma importação da biblioteca.
- Em **Playlist e Web**, escolha intervalo, ordem aleatória, adicione uma URL HTTPS ou indique jogos e aplicativos que devem pausar a reprodução.
- Em **Desempenho e áudio**, ajuste volume, pausa por bateria ou janela maximizada e conversão de vídeos de até cinco minutos. A conversão opcional precisa do FFmpeg no PATH. O arquivo original é preservado.
- O visualizador analisa a saída de áudio local com WASAPI. Nenhuma gravação é salva pelo Aura.
- Fechar a janela mantém o app na bandeja. Para sair, use o menu do ícone. **Restaurar Windows** recupera o papel de parede, cores e configuração anterior do TranslucentTB. Para desligar o início automático, desmarque a opção.
- As preferências, o backup e o cache ficam em `%LOCALAPPDATA%\AuraDesk`.

## Compatibilidade

Validado no Windows 11 24H2 x64. Requer .NET Framework 4.8. Páginas web precisam do Microsoft Edge WebView2 Runtime. Use apenas páginas e HTML de confiança. Esses conteúdos podem acessar a internet. A transparência completa da barra depende do TranslucentTB instalado. O aplicativo não inclui nem instala o TranslucentTB.

O acesso à Oficina é opcional. A galeria consulta as páginas públicas da Steam e abre as inscrições no cliente oficial. O download segue as regras da Steam. Vídeos locais compatíveis são reproduzidos diretamente. Cenas proprietárias aparecem como capas estáticas, que podem receber os efeitos do Aura. Páginas dependentes de APIs exclusivas de outros programas podem não funcionar.

A versão inicial usa uma área panorâmica para os monitores. Não inclui renderizador de cenas proprietárias, editor de malhas, rigging de personagens ou integração RGB. O custo de reprodução depende da mídia, do codec e do hardware.

## Android 8 ou superior

<p align="center"><img src="images/android.png" width="310" alt="Tela do Aura Desk instalada num Samsung"></p>

1. Instale o APK. Escolha uma paisagem ou toque em **Importar** para usar uma foto ou vídeo do aparelho.
2. Para imagens, ajuste chuva, faíscas, neve, relógio, modo noturno e limite de 12, 24, 30 ou 60 FPS. O modo noturno escurece o fundo das 19h às 7h.
3. Toque em **Definir papel de parede** e confirme na prévia do sistema. A tela de bloqueio depende do fabricante.
4. O Android pausa o serviço quando o fundo não está visível. Vídeos tocam em loop, sem som e sem os efeitos de imagem. Mantenha o arquivo escolhido no dispositivo.

O app móvel funciona offline e não pede acesso à internet. A versão inicial não inclui Oficina, áudio reativo, páginas web nem playlists. A prévia animada foi testada em um Samsung SM-A175F.

### Compilar o Android

Execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\android\build.ps1` com JDK 17, Android SDK 35 e Build Tools 35.0.0 instalados. O script gera `%TEMP%\AuraDesk-Android.apk` e usa uma chave de assinatura local em `%USERPROFILE%\.android\AuraDesk`. Preserve a chave para atualizações da sua própria compilação. Nunca a envie ao repositório.

## Compilar o Windows

Em um PowerShell no Windows x64, execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`. O script verifica os hashes dos pacotes do NuGet e usa o compilador do .NET Framework do Windows. Feche o aplicativo pela bandeja antes de substituir uma versão em execução.

O pacote Windows contém NAudio e WebView2. As licenças e avisos acompanham os binários. Os executáveis do Windows não possuem assinatura Authenticode.