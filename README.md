# Aura Desk

[Site de lançamento](https://auradesk-g4t0xx.vercel.app/) · [Como rodar o site](site/README.md)

Papéis de parede animados para Windows e Android. Funciona sem Wallpaper Engine e sem conta Steam.

**[Baixar para Windows x64](https://github.com/GABRIELMSORENSEN/AuraDesk/releases/download/v1.8.1/AuraDesk-1.8.1-Windows-x64.zip)** · **[Baixar APK Android](https://github.com/GABRIELMSORENSEN/AuraDesk/releases/download/v1.4.0/AuraDesk-Android.apk)** · [Versões e downloads](https://github.com/GABRIELMSORENSEN/AuraDesk/releases)

![Biblioteca atual do Aura Desk no Windows](site/public/windows.webp)

## Primeiros passos no Windows

1. Extraia o ZIP inteiro em uma pasta permanente e abra `AuraDesk.exe`. Mantenha as DLLs ao lado dele.
2. Abra **Wallpaper local** e escolha arquivos ou uma pasta. A importação de pasta lê fotos, GIFs e vídeos diretamente nela. Use o filtro **Locais** para reencontrá-los. Mantenha os originais no mesmo caminho.
3. Clique em **Estúdio** e ajuste partículas, brilho, escala, espelhamento, velocidade, parallax, cor, relógio e visualizador de áudio. Cada item guarda seus próprios ajustes.
4. Selecione **Salvar cena e aplicar**. A opção **Iniciar com o Windows** registra o aplicativo no login do seu usuário.

<p align="center"><img src="images/studio.png" width="430" alt="Estúdio de efeitos com prévia da paisagem"></p>

## Prévias e widgets no Windows

A tela inicial exibe o vídeo selecionado em movimento. Quando o original já está ativo, a prévia compartilha a imagem do desktop. Em **Downloads**, clique numa miniatura para ver a resolução, pausar, buscar um trecho, ouvir e aplicar o arquivo original.

Em **Widgets**, o Aura lista os skins instalados no Rainmeter. Selecione um para ver sua imagem. Quando não há uma captura salva ou prévia no pacote, ative um skin de confiança para gerar a miniatura. O botão **Centralizar** recupera um widget fora da tela. **Permitir arraste** volta a aceitar cliques depois de **Ignorar cliques**. Desmarque a opção de movimento livre para voltar a limitar o widget às bordas. O Rainmeter e os skins são opcionais e não acompanham o ZIP.

## Downloads e transferência USB

Na **Oficina Steam** do Windows, abra um item e clique em **Baixar**. O AuraDesk verifica a biblioteca, tenta obter o original pela API da Steam e, se necessário, tenta o SteamCMD configurado. Se esses caminhos não entregarem o item, a página abre no cliente Steam para você confirmar a inscrição. O cliente controla o acesso e a instalação. O AuraDesk verifica os pedidos a cada 15 segundos enquanto está aberto, inclusive na bandeja. Quando encontra o original compatível, o botão muda para **Aplicar**.

Para habilitar o SteamCMD opcional, abra o PowerShell na pasta extraída e execute .\Configurar-SteamCMD.ps1 -Login. A configuração baixa o cliente oficial, confere a assinatura da Valve e usa o nome de login da Steam. Para selecionar outra conta, acrescente -Conta seguido do nome de login. A autenticação é feita somente no SteamCMD da Valve. Depois clique em **Pendentes → Retomar**. Não inclua senha nem códigos do Steam Guard. O AuraDesk não lê credenciais do cliente Steam. Sem essa configuração, a fila registra a indisponibilidade e segue para o cliente.

Em **Pendentes**, consulte o estado e o **Histórico de erros**. Parar o acompanhamento não cancela inscrições na Steam. Após reiniciar, o AuraDesk volta a verificar pedidos pendentes no disco. Pedidos interrompidos em execução são reenfileirados ao abrir o aplicativo. A transferência direta reinicia do início. O AuraDesk processa até três pedidos em paralelo e reserva uma operação por vez para o SteamCMD. A importação verifica os arquivos copiados por SHA-256 e salva os metadados em Originais. A cópia local também ocupa espaço no disco do Windows.

O botão **Downloads** no Windows lista os itens já baixados pela Steam. Filtre por vídeo, cena, web ou importados. O filtro **Oficina** também inclui as capas de presets. Use **Atualizar** para refazer a leitura manualmente.

1. Abra o Aura Desk 1.3 no Android pelo menos uma vez para criar a pasta do aplicativo.
2. No Windows, instale o Android SDK Platform Tools e deixe o ADB no PATH ou na pasta padrão do SDK. Conecte o celular via USB com depuração autorizada apenas para o seu PC.
3. No Windows, clique em **Downloads → Enviar catálogo ao Android**. Isso envia títulos e capas. Para transferir o arquivo completo, selecione um vídeo e clique em **Enviar vídeo**. A opção também aparece no menu de contexto da biblioteca.
4. No celular, abra **Downloads → Atualizar**. **Oficina** reúne os itens sincronizados, **No celular** mostra os arquivos completos e **Importados** guarda os arquivos escolhidos pelo seletor do Android. Use **＋ Importar** para selecionar vários arquivos já baixados no próprio celular.

O botão **Enviar prévias** cria trechos curtos usando FFmpeg. O arquivo completo é enviado separadamente, com verificação SHA-256. Para levar todos os MP4 locais, abra um PowerShell na pasta extraída e execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\Send-Workshop.ps1 -AllVideos`. Confira o espaço livre no aparelho antes de transferir. Para arquivos acima de 1920 pixels, FFmpeg e FFprobe permitem criar uma cópia adicional em até 1080p sem substituir o original.

A transferência é local e manual. O catálogo não baixa itens da Steam diretamente no telefone. Cenas, presets e projetos web da Oficina usam a capa ou o GIF de prévia no Android, sem executar o projeto original. Os arquivos recebidos pelo Aura são removidos ao desinstalar o aplicativo. Depois da transferência, você pode desconectar o USB e desligar a depuração.

## Controles

- Clique com o botão direito na capa para favoritar, incluir na playlist, localizar a pasta ou remover uma importação da biblioteca.
- Em **Playlist e Web**, escolha intervalo, ordem aleatória, adicione uma URL HTTPS ou indique jogos e aplicativos que devem pausar a reprodução.
- Em **Desempenho e áudio**, ajuste volume, pausa por bateria ou janela maximizada e conversão de vídeos de até cinco minutos. A conversão opcional precisa do FFmpeg no PATH. O arquivo original é preservado.
- O visualizador analisa a saída de áudio local com WASAPI. Nenhuma gravação é salva pelo Aura.
- Fechar a janela mantém o app na bandeja. Para sair, use o menu do ícone. **Restaurar Windows** recupera o papel de parede, cores e configuração anterior do TranslucentTB. Para desligar o início automático, desmarque a opção.
- As preferências, o backup e o cache ficam em `%LOCALAPPDATA%\AuraDesk`.

## Compatibilidade

Validado no Windows 11 24H2 x64. Requer .NET Framework 4.8. Páginas web precisam do Microsoft Edge WebView2 Runtime. Use apenas páginas e HTML de confiança. Esses conteúdos podem acessar a internet. A opção **Barra transparente** é aplicada ao clicar, sem reaplicar o papel de parede. Desmarque para recuperar a configuração anterior. Requer o TranslucentTB da Microsoft Store já aberto pelo menos uma vez. O aplicativo não inclui nem instala o TranslucentTB.

O acesso à Oficina é opcional. A galeria consulta as páginas públicas da Steam e abre as inscrições no cliente oficial. O download segue as regras da Steam. Vídeos locais compatíveis são reproduzidos diretamente. O Aura Desk monta uma composição estática das cenas compatíveis sem abrir o Wallpaper Engine. Nem todos os efeitos, scripts e modelos são suportados. Uma inscrição na Oficina não garante que a Steam libere o pacote para a conta. Páginas dependentes de APIs exclusivas de outros programas podem não funcionar.

A versão inicial usa uma área panorâmica para os monitores. Não inclui renderizador de cenas proprietárias, editor de malhas, rigging de personagens ou integração RGB. O custo de reprodução depende da mídia, do codec e do hardware.

## Android 8 ou superior

<p align="center"><img src="images/android.png" width="310" alt="Tela do Aura Desk instalada num Samsung"></p>

1. Instale o APK. Escolha uma paisagem ou toque em **Importar** para usar uma foto ou vídeo do aparelho.
2. Para imagens, ajuste chuva, faíscas, neve, relógio, modo noturno e limite de 12, 24, 30 ou 60 FPS. O modo noturno escurece o fundo das 19h às 7h.
3. Arraste no centro da prévia para mover a imagem e use dois dedos para ajustar o zoom. Deslize na faixa inferior da prévia para trocar de arquivo ou toque em **Anterior** e **Próximo**. **Centralizar** restaura o enquadramento. O fundo aplicado não recebe gestos. Para mover novamente, abra o editor e reaplique.
4. Nos vídeos completos, use o controle de volume, pausa e busca. Escolha **Tela do celular** para conferir o corte vertical, ou **Janela ampla**. Ajuste zoom, posição, velocidade, brilho, saturação, contraste e espelhamento. O modo **Poupar GPU** reduz a frequência de desenho e dá preferência à versão compatível disponível.
5. Toque em **Aplicar** e confirme no seletor do Android. Para ouvir também na tela inicial do aparelho, marque **Som no fundo** antes de aplicar. O serviço para a reprodução quando o fundo não está visível. Mantenha o arquivo no dispositivo.

O app móvel funciona offline e não pede acesso à internet. A versão móvel não tem acesso direto à Steam, áudio reativo, páginas web nem playlists. A prévia animada foi testada em um Samsung SM-A175F.

### Compilar o Android

Execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\android\build.ps1` com JDK 17, Android SDK 35 e Build Tools 35.0.0 instalados. O script gera `%TEMP%\AuraDesk-Android.apk` e usa uma chave de assinatura local em `%USERPROFILE%\.android\AuraDesk`. Preserve a chave para atualizações da sua própria compilação. Nunca a envie ao repositório.

## Compilar o Windows

Em um PowerShell no Windows x64, execute `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`. O script verifica os hashes dos pacotes do NuGet e usa o compilador do .NET Framework do Windows. Feche o aplicativo pela bandeja antes de substituir uma versão em execução.

O pacote Windows contém NAudio e WebView2. As licenças e avisos acompanham os binários. Os executáveis do Windows não possuem assinatura Authenticode.
## Widgets e cores na versão 1.3

No Windows, abra **Widgets → Cores**. Selecione o tom no disco e ajuste o brilho e a opacidade. Ao salvar, o app cria uma cópia do INI original em `%LOCALAPPDATA%/AuraDesk/RainmeterBackup`. **Restaurar** recupera essa cópia inteira. Skins que definem as cores exclusivamente em arquivos externos podem não mudar.

No Android, abra **Widgets**. A primeira página mostra as adaptações de Mond e mnml UI. Use **Mais** e **Nativos** para trocar de página. Toque em uma miniatura para escolher ou remover e arraste na prévia. Abaixo da galeria há tamanho, cor, peso e opacidade por elemento. Aplique pelo seletor do Android.

As 20 composições de relógio e calendário são desenhadas no Android. O app não interpreta scripts do Rainmeter. As fontes das skins não acompanham a distribuição. Para usar as suas, copie os arquivos TTF e OTF licenciados para `Android/data/com.gabrielmsorensen.auradesk/files/Fonts` e reabra o app.

### Testes da Oficina no Windows

Execute .\tests\WorkshopE2E.ps1 no PowerShell com FFmpeg no PATH e as dependências da compilação disponíveis. O teste compila uma cópia temporária, simula o catálogo, a API, o SteamCMD e a abertura do cliente e usa controles WPF reais. Monta temporariamente GIF e MP4 no desktop e encerra o player de teste. O relatório results.txt fica na pasta temporária indicada. A autenticação e a entrega pela rede exigem validação separada.

O modo .\tests\WorkshopE2E.ps1 -Live consulta o item público 3852490266 e solicita sua abertura no cliente Steam. Usa o SteamCMD local se configurado. Se houver entrega, aplica o vídeo e encerra o player de teste. Caso contrário, verifica a indicação de espera sem confirmar inscrições. O resultado de espera não comprova um download autenticado.

O modo .\tests\WorkshopE2E.ps1 -Taskbar requer o TranslucentTB da Microsoft Store em execução com o perfil transparente. Exibe brevemente uma cor de referência na barra principal e restaura o arquivo anterior ao concluir. O teste mantém o backup na pasta temporária.
