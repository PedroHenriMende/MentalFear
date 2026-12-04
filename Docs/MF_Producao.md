# MF (MentalFear) — Documento de produção e continuidade

**Estado** — proposta de rebranding para desenvolvimento futuro. A referência jogável é o Quarto 13. A primeira entrega será um trecho completo em VR, da recepção ao primeiro encontro com a enfermeira.

## 1. Identidade e experiência

MF (MentalFear) é um terror narrativo em primeira pessoa ambientado no Hospital São Gabriel de Sertãozinho, um hospital brasileiro fictício. Mantém a visita a Vó Helena, a campainha da recepção, o Quarto 13 e a interação pelo olhar. A renovação dá ao hospital uma arquitetura crível, cria personagens próprios e faz cada susto revelar algo sobre o lugar ou sobre a família do protagonista.

- **Visual** — realismo envelhecido, superfícies PBR, escala humana e silhuetas legíveis a distância. Azulejo creme, granilite escuro e verde hospitalar dão unidade ao prédio. O azul descascado identifica portas do plantão. Vermelho aparece em pontos narrativos, como a cama e o carimbo de óbito.
- **Tensão** — ouvir uma presença, procurar sua origem, descobrir uma regra e eventualmente vê-la quebrar. Intervalos silenciosos devolvem controle ao jogador e fazem as cenas fortes funcionarem.
- **Interação** — olhar, confirmar, abrir, examinar e avançar. A cabeça controla o olhar e o cenário respeita a posição da câmera. O jogador pode concluir a história mesmo se estiver olhando para o lado quando um susto começa.
- **Escopo proposto** — campanha linear com dois desfechos, cerca de 35–50 minutos após validação em playtest. Um trecho de 5–8 minutos determina o padrão visual e técnico.

## 2. História jogável — A visita adiada

O protagonista volta a Sertãozinho depois de adiar duas vezes a visita à Vó Helena. No celular, a mensagem salva pede um casaquinho azul e oferece a bala de hortelã no bolso. A recepção e os prontuários do corredor repetem esses detalhes. No Quarto 13 ele percebe que a pulseira tem o próprio nome. Durante seus três dias de coma, Helena veio visitá-lo.

A recepção permanece visível até o recado terminar, mesmo se a campainha for acionada durante a fala. Uma pausa separa a mensagem do primeiro efeito de luz. No Quarto 13, a legenda acompanha a duração da fala e o jogador ainda tem um breve intervalo para olhar o casaco e a bala antes do escurecimento.

O Hospital São Gabriel de Sertãozinho é fictício. A Santa Casa de Sertãozinho é uma referência geográfica real documentada pela [Prefeitura](https://www.sertaozinho.sp.gov.br/portal/noticias/0/3/13126/reuniao-define-cronograma-para-inicio-dos-trabalhos-de-construcao-do-novo-predio-hospitalar-anexo-a-santa-casa/).

A versão Android combina os recursos locais da Asset Store, legendas para as falas em português enquanto a dublagem está pendente e o escaneamento Infinite de Lee Perry-Smith. O rosto foi convertido de glTF para OBJ, redimensionado e aplicado a personagens do hospital. [Fonte do modelo e dos mapas](https://github.com/mrdoob/three.js/tree/dev/examples/models/gltf/LeePerrySmith) · [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).
## 3. Direção de sustos e áudio

| Sequência | Preparação | Disparo | Recuperação |
|---|---|---|---|
| Vidro da porta azul | Chaves batem do outro lado e um fluorescente oscila uma vez | Quando o olhar encontra a janela, a enfermeira cruza o vidro em um único passo. Se o jogador ignorar a janela, ouve as chaves e vê a passagem adiante | A figura desaparece e deixa o crachá visível |
| Leito ocupado | Um colchão vazio range, depois volta ao silêncio | A cama vibra e uma mão estica o lençol de dentro para fora quando o jogador chega à marca | A mão recolhe. A pulseira fica iluminada e pode ser examinada |
| Maca do necrotério | Rodas passam atrás de uma cortina que permanece imóvel | Ferraz chama o número do leito. O paciente ergue o tronco, avança no piso e para antes de ocupar o espaço do jogador | O corredor de saída reacende. A etiqueta da maca fica disponível |
| Última chamada | A voz da avó chama do leito e um telefone toca na direção oposta | Quando o jogador confirma a chamada, o paciente aparece no batente. A luz do corredor expõe sua silhueta antes do ataque sonoro | Um som de linha desligada encerra o evento e o interfone permanece interativo |

Cada evento tem estados de armado, iniciado, concluído e restaurado. O gatilho exige contexto narrativo e pode combinar volume, olhar e janela de tempo. Um intervalo de segurança evita sobreposição. A sequência se conclui mesmo com a câmera desviada e persiste no checkpoint. A cena usa fontes de áudio espacial no mundo, buses separados para ambiente, voz e impacto e automação de volume durante falas. Registrar a distância mínima confortável e o pico sonoro nos testes do visor. Prever legendas, volume de sustos, opção de efeitos reduzidos e prévia confortável sem controle artificial da câmera.

## 4. Avaliação dos nove modelos enviados

Disponibilidade e licença declarada foram consultadas na API pública do Sketchfab em 29/11/2026. As contagens são o campo `faceCount` do catálogo. O arquivo exportado ainda precisa passar por inspeção de malha, materiais, dependências e direitos. Os itens estão em avaliação para a próxima etapa do projeto.

| Link | Autor e estado no catálogo | Decisão para o MF |
|---|---|---|
| [Project Playtime Huggy Jumpscare Rig](https://sketchfab.com/3d-models/project-playtime-huggy-jumpscare-rig-cd3ad8cc90f94ebeba331b307ef065d0) | NO DONT EAT ME CASEOH (Ferris wheel) · CC BY 4.0 · download · 141.527 faces e 1 animação | Referência do tempo de aparição. Huggy é de uma franquia existente. Criar personagem, rig e animação próprios |
| [Hospital](https://sketchfab.com/3d-models/hospital-27fef53db05c4f9a9227c74b550fd26c) | Linker_34 · Standard · download indisponível · 31.838 faces | Referência de escala, sombras e desgaste. Montar recepção e corredor modulares originais |
| [Nurse of Horror](https://sketchfab.com/3d-models/nurse-of-horror-1ff4e40c27724291ae4d9cfd51c57239) | Sebastian Kansik · CC BY 4.0 · download · 16.612 faces, sem animação listada | Candidata para validar escala e legibilidade. O autor declara inspiração em Silent Hill. Fazer revisão de semelhança antes do uso final e priorizar a enfermeira autoral |
| [Horror Creature PS1 PS2 Monster](https://sketchfab.com/3d-models/horror-creature-ps1-ps2-monster-commission-6b71f9343e1142159e6a32318b0e93cd) | McPato · licença ausente na API · download indisponível · 3.728 faces | Referência de estranheza. A estética PS1/PS2 diverge da direção realista. Modelar o paciente com formas, tecido e ritmo próprios |
| [Horror Hospital Room](https://sketchfab.com/3d-models/horror-hospital-room-86a88d99cb274e30a7ea96f1c1572044) | Gunnar Correa · CC BY 4.0 · download · 5.790 faces | Referência de composição. Testar objetos isolados e separação de malhas. Montar o Quarto 13 com peças modulares para controle de iluminação e colisão |
| [Doctor (Horror Hospital)](https://sketchfab.com/3d-models/doctor-horror-hospital-88233dd5f5cf4f1cbd97ff052ab91c70) | Sophynity · CC BY 4.0 · download · 16.392 faces, sem animação listada | Candidato a ator provisório para Ferraz. Inspecionar rig e materiais. A descrição também restringe a venda do modelo. Registrar os termos antes de distribuir o asset ou a build |
| [Hospital Door Horror](https://sketchfab.com/3d-models/hospital-door-horror-128a2e4c7448471ab8086541970721fb) | Stefan_dot_obj · licença ausente na API · download indisponível · 1.792 faces | Prioridade visual. Criar uma porta azul autoral com janela aramada, batente, pivô de dobradiça e maçaneta. Abrir solicitação ao autor apenas se o proprietário do projeto quiser licenciar o modelo exato |
| [Old and worn out hospital bed](https://sketchfab.com/3d-models/old-and-worn-out-hospital-bed-b30a6e69d5d849c78abb2f760791c0d1) | Javier Pozo · CC BY 4.0 · download · 526 faces | Candidata para bloqueio de cena. Como peça principal em primeiro plano, usar tubo arredondado, costura, dobras no lençol, rugosidade e manchas por decal. Se a silhueta falhar no visor, criar a cama autoral |
| [Hospital Props Horror themed](https://sketchfab.com/3d-models/hospital-props-horror-themed-ad16e3f649b749ec88eab9d2a88d69a6) | Thunder · Standard · download indisponível · 14.053 faces | Referência de conjunto e desgaste. Adquirir uma alternativa licenciada ou modelar bandeja, biombo, carrinho e luvas |

## 5. Fontes para aquisição

| Fonte | Aplicação no MF | Verificação por item |
|---|---|---|
| [Fab](https://www.fab.com/) | Kits hospitalares, props PBR e superfícies escaneadas | Formato disponível para Unity, dependências e licença da página. [Licença Standard](https://www.fab.com/eula) |
| [Poly Haven](https://polyhaven.com/) | Metais, cerâmica, concreto e HDRIs para testes de materiais | CC0. Registrar a origem do arquivo. [Licença](https://polyhaven.com/license) |
| [ambientCG](https://ambientcg.com/) | Granilite, reboco, tinta, tecido e superfícies repetíveis | CC0. Registrar o identificador do material e os mapas usados. [Licença](https://docs.ambientcg.com/license/) |
| [Sketchfab](https://sketchfab.com/) | Props pontuais e referências autorais | Download habilitado, licença, titularidade e crédito. [Diretrizes de licença e atribuição](https://sketchfab.com/developers/download-api/guidelines) |
| [Freesound](https://freesound.org/) | Chaves, ventilação, metal e ruído de interface | Preferir CC0 e CC BY. Registrar autor, licença e alterações para os clips usados. [Perguntas sobre licenças](https://freesound.org/help/faq/) |

Para cada aquisição, guardar URL, autor, versão, licença, data, comprovante quando existir, caminho no Unity e mudanças feitas. Creditar os itens CC BY com autor, fonte, licença e indicação de alterações. Antes de enviar o projeto-fonte ou abrir o Git, revisar os direitos de redistribuição dos arquivos brutos. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

## 6. Produção de arte original e integração no Unity

1. **Bloquear** recepção, corredor e quarto em metros. Usar a escala do jogador, dos puxadores e da cama como referência para câmera sentada e em pé.
2. **Modelar** em Blender um kit de parede, rodapé, azulejo, batente, porta, visor, lâmpada e piso. Produzir geometria detalhada para bordas e formas vistas de perto e gravar detalhes finos em mapas normais e de rugosidade. Esculpir os personagens e preparar malhas de deformação, olhos, mãos, costuras e rig para animação.
3. **Criar a porta azul primeiro**. Separar batente, folha, vidro e maçaneta. Ajustar o pivô da folha à dobradiça. Montar um prefab que usa a interação e a animação existentes da porta, com colisores simples, sem bloquear o retículo. Pintura azul descascada junto às áreas de uso, vidro aramado e placa 13 formam o motivo visual.
4. **Texturizar** com albedo sem iluminação gravada, normal e mapas de material em URP. Reservar maior resolução para a porta, a cama e o paciente vistos de perto. Criar versões para distância, mipmaps e LOD com transições inspecionadas no visor. Validar orientação de normal map e empacotamento de canais por fornecedor.
5. **Montar e iluminar** com luz pré-calculada para arquitetura, probes para personagens e uma lanterna dinâmica. Investir em contraste entre áreas, leitura do rosto e brilho do vidro. Medir o custo de transparência, sombras e pós-processamento antes de multiplicar os efeitos pelo corredor.
6. **Integrar** em cenas novas de produção no futuro. Usar prefabs com referências serializadas. Preservar os arquivos `.meta` e mover assets pelo Editor quando houver migração. Guardar fonte Blender e texturas de trabalho separadamente dos arquivos de distribuição.

## 7. Projeto atual e plano técnico

- Base local em Unity **6000.3.29f1 LTS**, URP 17.3.0, Input System 1.20.1 e Google Cardboard XR 1.36.0. A configuração atual usa Android ARM64, IL2CPP e OpenGLES3. O identificador Android existente é `br.edu.projetorv.quarto13`. O nome de trabalho passa a **MF (MentalFear)**. Nome exibido no Unity e nome da pasta serão tratados quando a migração começar. [Configuração do Cardboard no Unity](https://developers.google.com/cardboard/develop/unity/quickstart)
- Cena da lista de build `Assets/Quarto13/Scenes/Quarto13.unity`. Prévia com modelos `Assets/Quarto13Store/Quarto13_AssetStore_Preview.unity`. O gerador da família `Quarto13Scene` precisa ser considerado antes de editar cenas que ele recria. `Assets/Quarto13Store` está no Git ignore. O [catálogo legado](Assets_Quarto13.md) documenta os encaixes existentes.
- Reaproveitar `VRGazeInteractor`, `VRTeleportPoint`, `DoorInteractable`, `ScareEvent`, `IntroSequence` e `EndingSequence` como referências iniciais. O primeiro refactor deve sair de uma necessidade do trecho jogável. Centralizar progresso de sala e checkpoints quando os novos eventos precisarem compartilhar estado.
- **Plataforma inicial assumida** — Android/Cardboard, por ser a base do projeto. A decisão de ter Quest ou PC VR implica outro perfil de build e, para Quest ou PC, controles e testes próprios. Validar o dispositivo real primeiro. No trecho piloto, registrar CPU, GPU, memória, tempos de carregamento e quedas no instante de cada susto. Em tela de 60 Hz, o orçamento inicial de quadro é 16,7 ms. Usar o refresco real do dispositivo e testar estabilidade por pelo menos 15 minutos. [Otimização de URP em XR móvel](https://developer.android.com/develop/xr/unity/performance/urp-asset-settings)
- **Armazenamento** — o espaço de trabalho pode ter 5–10 GB de fontes e texturas. Uma edição instalada nessa faixa é uma possibilidade a validar por plataforma. Tamanho em disco, memória residente e tempo por quadro são medidas distintas. Para Play, se a edição superar 4 GB de download comprimido no momento da instalação, estudar entrega por pacotes adicionais e validar os limites no Play Console. Não fazer a distribuição depender de um APK monolítico desse tamanho. [Limites de tamanho do Google Play](https://support.google.com/googleplay/android-developer/answer/9859372)

## 8. Ordem de execução e aceite

| Etapa | Entrega verificável |
|---|---|
| 0. Preservar a base | Registrar a cena e o perfil que funcionam. Conferir diffs locais, executar prévia e fazer um teste no aparelho-alvo. Registrar os números de referência |
| 1. Piloto de arte | Recepção, porta azul autoral, trecho de corredor e cama. Inspecionar no editor e no visor, com escala natural e materiais coerentes |
| 2. Trecho jogável | Da chegada à primeira aparição. Uma pista obrigatória, um checkpoint, áudio espacial e retorno normal do controle depois do susto |
| 3. Produção | Construir demais alas, personagens, vozes e os finais. Registrar direitos por asset e os caminhos usados em cada cena |
| 4. Validação | Percorrer do início aos dois desfechos, retomar após pausa e após reiniciar, jogar olhando para fora do enquadramento durante sustos, testar registro de pistas, medir CPU/GPU e memória em cenas de pico e verificar instalação no aparelho |

### Para a próxima sessão

O piloto da porta azul usa a primeira porta interativa do corredor. Abra `Assets/Quarto13/Scenes/MF_PortaAzul_Piloto.unity` ou gere a cena pelo menu **MF → Gerar prévia da porta azul**. No Play Mode, toque a campainha, avance pela primeira seta e confirme a interação olhando para a porta. Confira a leitura do interior pelo visor, a abertura em torno da dobradiça e a progressão após o evento da sala. A porta usa materiais URP e geometria gerada no Editor nesta versão.

Na aba **Game**, segure o botão direito e mova o mouse para girar a câmera. Clique com o botão esquerdo para acionar o objeto sob o retículo. Solte o botão direito ou pressione **Esc** para liberar o cursor. O funcionário da recepção e a enfermeira do corredor usam rostos e caminhada procedural provisórios. Os ZIPs da enfermeira, do médico, do quarto e da cama do Sketchfab são necessários para inspecionar os modelos, preparar materiais e integrar personagens com rig.

A decisão que mais afeta a produção é a plataforma principal. Informar **modelo do celular e visor Cardboard**, **modelo do Quest** ou **configuração do PC e visor** conforme o alvo. Se houver intenção de publicar, registrar o canal previsto e orçamento de compra de assets. Quando houver arquivos baixados, guardar os ZIPs originais e os comprovantes para inspeção. As gravações podem esperar até o piloto fechar o roteiro. Para elas, serão úteis vozes em português brasileiro para Vó Helena, Ferraz e o interfone.
