# Quarto 13 · Tutorial de montagem e entrega

Projeto de Realidade Virtual em uma cena para Android, Unity 6.3 LTS, URP e Cardboard 1.36.0. O fluxo é recepção, desmaio, corredor, final. Mire no alvo e toque. A cabeça controla a rotação. As únicas mudanças de posição são os teleportes.

## 1. Planta e coordenadas

Unidade de referência de 1 Unity unit por metro. Use Y para altura, +Z para frente e +X para direita. Recepção de **8 × 10 m**, com pé-direito de **3,2 m**. Ela ocupa X de −4 a +4 e Z de −17 a −7. Jogador no início em (0; 1,60; −15), campainha em (0; 1,18; −12,80) e balcão em Z=−12,55. O corredor começa em Z=0 e termina em Z=42, com **42 × 3,6 m** e pé-direito de **3 m**. As salas regulares são de **4 × 4 × 3 m** a partir das aberturas laterais. A sala final fica de Z=42 a Z=46. O Almoxarifado tem uma fachada e um fundo fechado.

| Trecho | Centro da abertura no piso (X; Y; Z) | Centro do collider da seta (X; Y; Z) | Destino vazio (X; Y; Z) |
|---|---|---|---|
| Desmaio → início do corredor | — | — | (0; 1,60; 2) |
| 01 Rouparia, esquerda | (−1,80; 0; 8) | (0; 0,38; 5,40) | (0; 1,60; 8) |
| 02 Consultório, direita | (+1,80; 0; 13) | (0; 0,38; 11,40) | (0; 1,60; 13) |
| 03 Pediatria, esquerda | (−1,80; 0; 18) | (0; 0,38; 16,40) | (0; 1,60; 18) |
| 04 Enfermaria, direita | (+1,80; 0; 23) | (0; 0,38; 21,40) | (0; 1,60; 23) |
| 05 Raio-X, esquerda | (−1,80; 0; 28) | (0; 0,38; 26,40) | (0; 1,60; 28) |
| 06 Necrotério, direita | (+1,80; 0; 33) | (0; 0,38; 31,40) | (0; 1,60; 33) |
| Falsa, direita | (+1,80; 0; 10,25) | — | — |
| 13 Quarto 13, frente | (0; 0; 42) | (0; 0,38; 36,40) | (0; 1,60; 40) |
| Final → ao pé da cama | — | — | (0; 1,60; 42,60) |

Da posição de cada porta, o susto aparece aproximadamente a 2–3 m dos olhos, conforme a profundidade da figura. Depois de um teleporte lateral, volte o olhar ao centro do corredor e mire abaixo da linha dos olhos para encontrar a seta seguinte.

## 2. Abrir no Unity Hub e gerar a cena

1. No Unity Hub, instale **Unity 6.3.29f1 LTS** com **Android Build Support**, **Android SDK & NDK Tools** e **OpenJDK**. [Página da versão](https://unity.com/releases/editor/whats-new/6000.3.29f1)
2. Em **Projects → Add → Add project from disk**, selecione a pasta com `Assets`, `Packages` e `ProjectSettings`. Abra e espere o Package Manager resolver o manifesto.
3. Confirme Google Cardboard XR Plugin **1.36.0**. Se precisar reinstalar, use **Window → Package Manager → + → Install package from git URL** e cole `https://github.com/googlevr/cardboard-xr-plugin.git#v1.36.0`. Na aba **Samples**, importe **Hello Cardboard**. [Guia do Google Cardboard](https://developers.google.com/cardboard/develop/unity/quickstart?hl=pt-br)
4. Importe **Window → TextMeshPro → Import TMP Essential Resources**. Confira a fonte `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`.
5. Use **Quarto 13 → Gerar cena com HelloCardboard**. O gerador constrói o hospital, configura URP e fog, copia o **Player** da cena oficial e salva a cena em `Assets/Quarto13/Scenes/Quarto13.unity`. O menu de prévia gera outra cena para inspecionar no Editor. Se gerar a prévia, volte a gerar a cena Cardboard antes do build.
6. Salve e versione a cena gerada e seus `.meta`, além dos materiais, clipes e configurações gerados. Ajustes manuais na cena devem ser salvos após a última geração.

## 3. Hierarquia final

```text
Quarto13.unity
├── Player
│   └── Main Camera [Camera, Audio Listener, Tracked Pose Driver, VRGazeInteractor]
│       ├── CardboardReticlePointer [componente da amostra]
│       ├── Fade quad [Mesh Renderer, ScreenFader]
│       └── Mensagem 3D [TextMeshPro]
└── Hospital São Gabriel de Sertãozinho
    ├── Recepção
    │   ├── Piso, paredes, cadeiras, balcão, placas e duas luzes
    │   └── Campainha [Box Collider, IntroSequence, Audio Sources]
    ├── Corredor [desligado até o fade preto]
    │   ├── Piso, paredes, teto, luminárias e duas luzes
    │   ├── Setas
    │   │   ├── Seta 01 [ativa quando o corredor ativa]
    │   │   └── Setas 02–07 [desativadas até a porta anterior]
    │   ├── 01 Rouparia / 02 Consultório / 03 Pediatria
    │   ├── 04 Enfermaria / 05 Raio-X / 06 Necrotério
    │   │   └── Cada sala: Entrada → Dobradiça → Folha e Alvo da porta
    │   │       Evento, Áudio 3D, figuras e Registro do plantão
    │   ├── Falsa Almoxarifado [batidas e voz]
    │   ├── 13 Quarto 13 [entrada, cama, paciente, aparelhos, voz]
    │   └── Bipe cardíaco [Audio Source]
    ├── Destinos [Início, Destino 01–07, Destino ao pé da cama]
    ├── Áudio corredor [Audio Source]
    └── Final [EndingSequence]
```

A localização exata do Tracked Pose Driver e do retículo segue o Player importado. No Editor, selecione a câmera filha efetiva para verificar os componentes de pose e o `VRGazeInteractor`.

## 4. Scripts completos e Inspector

| Script completo | GameObject e função |
|---|---|
| [VRGazeInteractor.cs](../Assets/Quarto13/Scripts/VRGazeInteractor.cs) | Main Camera. Leitura única do toque e raycast com `GetComponentInParent`. Controla as quatro fases. |
| [VRTeleportPoint.cs](../Assets/Quarto13/Scripts/VRTeleportPoint.cs) | Setas. Usa `player.position = destination.position`, disponibiliza a porta e esconde a seta visitada. |
| [DoorInteractable.cs](../Assets/Quarto13/Scripts/DoorInteractable.cs) | Entrada. Abre pela dobradiça, protege a progressão e ativa a próxima seta. |
| [ScareEvent.cs](../Assets/Quarto13/Scripts/ScareEvent.cs) | Evento. Dispara uma vez, controla áudio, grupos, movimento, rotação, partículas e pausas. |
| [FlickerLight.cs](../Assets/Quarto13/Scripts/FlickerLight.cs) | Recepção e eventos selecionados. Guarda e restaura o estado das luzes. |
| [ScreenFader.cs](../Assets/Quarto13/Scripts/ScreenFader.cs) | Fade quad. Controla a transparência do material por olho. |
| [IntroSequence.cs](../Assets/Quarto13/Scripts/IntroSequence.cs) | Campainha. Toca, pisca, apaga, teleporta, volta e avisa. |
| [EndingSequence.cs](../Assets/Quarto13/Scripts/EndingSequence.cs) | Final. Posiciona ao pé da cama sob fade, toca a voz e mostra a mensagem. |

### 4.1 Player, recepção, setas e final

| Objeto | Campo | Valor |
|---|---|---|
| Player | Transform.position | (0; 1,60; −15) |
| Main Camera | Local Position, Tag, Near, Far | (0; 0; 0), MainCamera, 0,05, 95 |
| Tracked Pose Driver | Tracking Type | Rotation Only quando esse campo existe na amostra |
| CardboardReticlePointer | Reticle Interaction Layer Mask | Interactive |
| VRGazeInteractor | player, interactive, reach | Player, Interactive, 6,5 m |
| VRGazeInteractor | bell, ending, message | Campainha, Final, Mensagem 3D |
| Placa de mensagens 3D | Posição local na câmera, conteúdo | (0; 0,79; 2), fundo de contraste, friso e TextMeshPro 3D |
| Fade quad | Local Position, Local Scale | (0; 0; 0,30), (2,4; 2,4; 1) |
| Fade quad | Material, Queue, Collider | URP/Unlit Transparent preto, 3900, nenhum |
| Mensagem 3D | Material | TMP Distance Field Overlay, fila 4000. Continua sendo um objeto no mundo 3D. |
| Campainha | Layer, Collider | Interactive, Box Trigger (0,65; 0,42; 0,65) |
| IntroSequence | fader, receptionLights, corridorStart | Fade quad, FlickerLight da recepção, Início corredor |
| IntroSequence | bellSound, ringing, lobbyMusic, corridorAmbience | Campainha, zumbido, loop recepção, loop corredor |
| IntroSequence | reception, corridor | Recepção, Corredor |
| FlickerLight da recepção | lights, pulses, offSeconds, onSeconds | Luz balcão + Luz entrada, 2, 0,50, 0,50 |
| Seta 01–07 | Layer, Collider | Interactive, Box Trigger (1,12; 0,71; 0,68) |
| Seta 01–07 | destination, destinationDoor | Destino da mesma linha na planta e porta correspondente |
| Seta 01–07 | arrivalHint | Orientação do trecho seguinte, visível por 5 s |
| Final | fader, bedside, bedsideLight | Fade quad, Destino ao pé da cama, Luz junto à cama |
| Final | monitor, voice, ambience | Bipe cardíaco, Voz de Vó Helena, Áudio corredor |
| Fog | Modo, densidade, cor | Exponential, 0,067, #121B20 |

### 4.2 Sete portas do percurso e a falsa

Campos comuns de `DoorInteractable`: **hinge** = Dobradiça, **target** = Alvo da porta com Box Trigger **1,22 × 2,14 × 0,15 m** na layer **Interactive**, **openAngle** = −104°, **openingTime** = 0,85 s, **audioSource** = áudio 3D de abertura. A folha tem 1,24 × 2,16 × 0,085 m. A dobradiça fica no canto esquerdo no espaço local da entrada. Mantenha a camada Default na geometria decorativa.

| Porta | startsAvailable | locked | finalDoor | prerequisites | scare | nextArrow |
|---|---|---|---|---|---|---|
| 01 Rouparia | Não | Não | Não | Vazio | Lençol | Seta 02 |
| 02 Consultório | Não | Não | Não | Vazio | Esqueleto | Seta 03 |
| 03 Pediatria | Não | Não | Não | Vazio | Palhaço | Seta 04 |
| 04 Enfermaria | Não | Não | Não | Vazio | Silhuetas | Seta 05 |
| 05 Raio-X | Não | Não | Não | Vazio | Televisão | Seta 06 |
| 06 Necrotério | Não | Não | Não | Vazio | Gaveta | Seta 07 |
| 13 Quarto 13 | Não | Não | Sim | Portas 01–06 | Vazio | Vazio |
| Falsa Almoxarifado | Sim | Sim | Não | Vazio | Voz de dentro | Vazio |

`handleSound` fica vazio nas sete portas do percurso. Na falsa use **batidas** e configure o evento de voz com **delay = 0,66 s**. A tentativa falsa nunca altera a progressão.

### 4.3 ScareEvent por sala

Campos omitidos ficam vazios, desmarcados ou no padrão. Cada sala regular mostra um registro de plantão após 7 s, ou 11 s na Enfermaria. O valor de `holdSeconds` é a pausa de observação após a ação, antes da liberação da seta.

| Porta | Campos do evento | holdSeconds |
|---|---|---|
| 01 | activate = Lençol, movingObject = Lençol, endPoint = Destino do lençol, rotationDelta = (84; 0; −8), moveSeconds = 1,4, hideAfterMotion = Lençol, showAfterMotion = Lençol caído, sound = buu, followUpSound = risada | 31 s |
| 02 | flicker = Luz frente, 1 pulso de 0,5 s apagado, darkSwapDelay = 0,5, movingObject = Pivô do esqueleto, rotationDelta = (−72; 0; 0), moveSeconds = 0,48, followUpSound = ossos | 35 s |
| 03 | activate = Palhaço + Luz surpresa, particles = Confete, sound = corneta, hideAtEnd = Luz surpresa | 35 s |
| 04 | flicker = Luz fundo, 1 pulso apagado de 1,1 s, darkSwapDelay = 0,62, switchOffAfterDark = Silhuetas longe, switchOnAfterDark = Silhuetas perto, sound = tensão | 37 s |
| 05 | activate = Estática, transient = Rosto distorcido, transientSeconds = 1, sound = estática, followUpSound = grito | 36 s |
| 06 | movingObject = Gaveta móvel, endPoint = Gaveta aberta, moveSeconds = 0,85, secondMovingObject = Dobradiça do braço, secondRotationDelta = (−82; 0; 0), flicker = Luz frente + Luz fundo, 2 pulsos de 0,52 s, sound = gaveta, startLoopAtEnd = Bipe cardíaco | 37 s |
| Falsa | delay = 0,66, source = Voz de dentro, sound = ocupado | 1 s |

## 5. Figuras, iluminação e som

1. **Rouparia.** Crie uma esfera achatada para o lençol, esferas estreitas nas bordas e dois olhos pretos. Anime o grupo em direção à entrada, mantendo o ponto final no interior da sala, e troque por um cubo baixo branco no chão. Toque a risada depois da queda.
2. **Consultório.** Use uma esfera para o crânio, cubo estreito para a coluna, cinco elipsoides para costelas e cubos finos para braços e pernas. Ponha o pivô na base e um armário no fundo. O grupo cai para a frente após a breve queda de luz.
3. **Pediatria.** Use esferas para macacão, cabeça, nariz, cabelo e botas. Faça a corneta com uma haste e um elipsoide. Desative o grupo e a luz quente no início. Confete com emissão única de 48 partículas, duração de 1,3 s e máximo de 60.
4. **Enfermaria.** Faça macas com cubos e colchões baixos. Crie pares de silhuetas de esferas e hastes, voltados à porta. Posicione um grupo ao fundo e outro a aproximadamente 0,79 m para dentro da sala. Troque os grupos durante o escurecimento.
5. **Raio-X.** Monte a TV com um cubo largo, frente escura e uma segunda superfície de ruído atrás da máscara facial. Use elipsoides assimétricos para cabeça, olhos e boca, com inclinação de 12°. Desative rosto e estática inicialmente.
6. **Necrotério.** Faça três frentes metálicas com cubos e transforme a frente do meio em gaveta móvel. No pivô acima da borda, use uma haste e uma esfera oval para o antebraço e a mão. A gaveta desliza e o braço cai sem passar do batente.
7. **Quarto 13.** Coloque cama, colchão, travesseiro, silhueta deitada, pulseira 013, monitor lateral e um fio ligando o paciente. Use cubos finos para desenhar o traçado do monitor. Eleve o destino do jogador a 1,60 m, ao pé da cama.
8. **Luz e conforto.** Mantenha duas luzes realtime no corredor, mais uma temporária na Pediatria ou no final. Na recepção ficam duas luzes separadas que são desligadas junto com o cenário. Para bake, marque apenas paredes, teto e mobília fixa como **Contribute GI**, adicione luzes baked para preenchimento e gere os mapas em **Window → Rendering → Lighting**. Conserve as luzes das piscadas em realtime e calibre o preenchimento para que a queda de luz continue perceptível. O protótipo usa iluminação realtime limitada e materiais simples enquanto o bake é preparado.
9. **Som.** Os efeitos incluídos são sintetizados. As vozes provisórias usam síntese em português. Para regravar, mantenha `Assets/Quarto13/Audio/avo.wav` com “Acorda, meu filho... a vó tá aqui.” e `Assets/Quarto13/Audio/ocupado.wav` com “Tá ocupado!”. Use WAV mono, ajuste o volume ouvindo no celular e versione apenas arquivos com direitos de redistribuição. O Freesound oferece [Heartbeat with beep de b-train (CC0)](https://freesound.org/people/b-train/sounds/410379/) e buscas por `service bell`, `door knock` e `party horn`. Para CC BY, guarde autor, título, URL, licença e alterações. Confira os termos de cada arquivo antes de colocar o WAV no repositório. [Licenças do Freesound](https://freesound.org/help/faq/)
10. **Asset Store.** [Free Horror Ambience](https://assetstore.unity.com/packages/audio/ambient/free-horror-ambience-186150) é uma opção para substituir o loop. Confira se sua licença autoriza a distribuição no formato pretendido antes de subir os arquivos-fonte em um repositório aberto. A versão preparada roda com os sons próprios e evita essa dependência.

## 6. Fundamentos do Android e seis rodadas de teste

1. **Plataforma.** Abra **File → Build Profiles → Android → Switch Platform**. Em **Project Settings → XR Plug-in Management → Android**, marque **Cardboard XR Plugin** e **Initialize XR on Startup**. Use a lista global de cenas com apenas `Quarto13.unity`.
2. **Player Settings.** Execute **Quarto 13 → Aplicar configurações Android**. Confira a tabela no Inspector. Se o Editor solicitar reinício para ativar o Input System, reinicie antes de testar.
3. **Gradle.** Em **Player → Publishing Settings**, confirme **Custom Main Gradle Template** e **Custom Gradle Properties Template**. O menu injeta as quatro dependências no bloco `dependencies` mantendo `**DEPS**` e adiciona as duas propriedades.
4. **Build.** Desmarque **Build App Bundle (Google Play)**, **Export Project** e **Development Build** para a entrega. Use **Quarto 13 → Gerar APK Cardboard** ou **Build** em Build Profiles e salve em `Builds/Quarto13.apk`.
5. **Instalação.** Conecte o Android com depuração USB, aceite a autorização no aparelho e use **Build and Run** ou `adb install -r Builds/Quarto13.apk`. Teste a orientação, os dois olhos, o giroscópio e o toque antes de inserir o celular no visor.
6. **Tempo e conforto.** Alvo de 5–8 min com as pausas dos eventos e leitura dos registros. Cronometre duas partidas completas. Compare os dois olhos durante o fade e verifique se os sustos mantêm distância confortável.

| Campo | Configuração |
|---|---|
| Default Orientation | Landscape Left |
| Optimized Frame Pacing | Desligado |
| Graphics APIs | Auto desligado, apenas OpenGLES3 |
| Minimum API Level / Target API Level | 26 / 35 ou maior |
| Scripting Backend / Target Architectures | IL2CPP / somente ARM64 |
| Internet Access / Active Input Handling | Require / Input System Package (New) |
| Application Entry Point | Activity |
| XR Android | Cardboard XR Plugin + Initialize XR on Startup |

```gradle
dependencies {
    implementation 'androidx.appcompat:appcompat:1.6.1'
    implementation 'com.google.android.gms:play-services-vision:20.1.3'
    implementation 'com.google.android.material:material:1.12.0'
    implementation 'com.google.protobuf:protobuf-javalite:3.19.4'
    **DEPS**
}
```

```properties
android.enableJetifier=true
android.useAndroidX=true
```

| Rodada | Fazer no APK | Critério de aprovação |
|---|---|---|
| 1. Mapa e teleporte | Toque a campainha e mire na primeira seta. Gire a cabeça antes de teleportar. | Tela dividida, mira alinhada, posição em Y=1,60 e orientação da cabeça preservada. |
| 2. Portas | Tente antecipar a porta distante, abra as portas na ordem e teste o Almoxarifado. | Dobradiças giram para o interior, próxima seta aparece somente após o evento e porta falsa não avança. |
| 3. Desmaio/fade | Feche e reabra o app; toque a campainha duas vezes, olhando cada olho. | Piscada lenta por 2 s, fade de 1,5 s, retorno de 2 s, teleporte sob preto e texto por 3 s. |
| 4. Sustos | Faça um passe por sala e toque de novo durante e depois de cada efeito. | Rosto de TV por 1 s, silhuetas trocadas sob pouca luz, cada evento apenas uma vez. |
| 5. Final | Chegue à porta 13, toque e tente clicar durante a sequência. | Veja o paciente e o monitor, ouça a fala, leia a revelação com fundo preto e confirme que os cliques ficam bloqueados. |
| 6. Áudio e luz | Jogue com volume médio e observe aquecimento, legibilidade e estabilidade. | Bipe começa após o necrotério, efeito grave moderado, captions confortáveis e no máximo quatro luzes realtime ativas. |

## 7. GitHub e entrega

1. Mantenha na raiz `Assets/`, `Packages/`, `ProjectSettings/`, `Docs/`, `Builds/`, `.gitignore` e `README.md`. Inclua a cena salva, os `.meta`, o sample necessário ao rig e as configurações XR. O APK deve constar no repositório em `Builds/Quarto13.apk`.
2. Capture no celular a **recepção**, o **corredor** e uma imagem com o **estéreo** evidente. Salve em `Docs/prints/` e referencie no README com Markdown. Para copiar uma captura com ADB, use `adb shell screencap -p /sdcard/Download/quarto13.png` e depois `adb pull /sdcard/Download/quarto13.png Docs/prints/`. A planta do README é uma ilustração técnica.
3. No Git local, antes do commit, confirme que o APK está no caminho certo e que o ignore não o esconde:

```powershell
Get-Item Builds/Quarto13.apk | Select-Object Name,Length
git check-ignore -v Builds/Quarto13.apk
git status --short
```

4. GitHub bloqueia arquivos acima de **100 MiB**, ou 104.857.600 bytes, no Git comum. Para um APK acima desse tamanho, habilite Git LFS antes do primeiro commit do APK e adicione também `.gitattributes`. Um Release pode servir como espelho para download. [Limites de arquivos do GitHub](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)

```powershell
git lfs install
git lfs track "Builds/*.apk"
git add .gitattributes Builds/Quarto13.apk
git lfs ls-files
```

5. Crie um repositório GitHub vazio com acesso para o docente, ou aponte para o repositório da turma. Na pasta local faça commit e push. Substitua `SEU_USUARIO` pelo login correto e, se `origin` já existir, confira a URL antes de trocar.

```powershell
git add Assets Packages ProjectSettings Docs README.md .gitignore Builds/Quarto13.apk
git commit -m "Entrega do Quarto 13 para Android"
git remote add origin https://github.com/SEU_USUARIO/quarto-13.git
git push -u origin main
```

6. Abra o repositório no navegador com o mesmo acesso do avaliador, acesse `Builds/Quarto13.apk`, baixe e instale essa cópia. Confira que o arquivo é o APK real, inclusive se usar LFS. Envie a URL do repositório.

## 8. Problemas comuns e soluções

| Sintoma | Onde conferir |
|---|---|
| Package Manager relata erro de Git ou host | Confirme conexão, Git no PATH e a URL completa com `#v1.36.0`. Em rede institucional, confira se o GitHub está acessível. |
| Mensagem de licenciamento ou Editor não abre | Abra Unity Hub diretamente na sessão do Windows, confirme o login/licença do Editor e tente um patch 6000.3.x com o módulo Android da mesma versão. |
| Menu reclama de sample ou fonte | Importe Hello Cardboard em **Samples** e conclua **Import TMP Essential Resources**. |
| Android mostra uma imagem única | Confira se usou **Gerar cena com HelloCardboard**, com loader habilitado no Android e inicialização automática. |
| Retículo muda, clique falha | Confirme o Input System, a máscara `Interactive` no retículo e no interator, collider trigger e alcance de 6,5 m. No Editor, dê foco ao Game View; ajuste o olhar pela rotação da câmera no Inspector quando necessário. |
| Porta abre em torno do centro ou para fora | Confira o pivô na dobradiça, a folha deslocada localmente e a rotação local de −104°. |
| Seta ou porta 13 não aparece | Confirme que o evento anterior terminou, `nextArrow` está preenchido e a seta tem `destinationDoor`. A final exige as seis referências em `prerequisites`. |
| Fade dá preto permanente ou some em um olho | Confirme o Quad sem collider, material URP Unlit transparente, escala e posição local, clip plane de 0,05 m e filas do fade e da legenda. |
| Build reclama do Gradle ou versão do SDK | Regere os templates no próprio Unity 6.3, reaplique o menu Android e confirme SDK, NDK e OpenJDK instalados pelo Hub. |
| Aparelho não aparece no ADB | Desbloqueie o aparelho, use cabo USB de dados e autorize a depuração. Use o `adb` do Android SDK instalado pelo Hub. |
| APK aparece como um ponteiro | Confira se o push colocou o objeto no Git LFS. Use `git lfs pull` em um clone de teste e confirme a instalação. |

**Verificação desta versão.** O projeto está preparado para a geração da cena em Unity 6.3 LTS. A cena, o APK, a duração real e a estereoscopia precisam de validação no ambiente de build e no aparelho.
