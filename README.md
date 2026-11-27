# Pomo de Éris

Jogo promocional feito em Unity como Trabalho de Conclusão de Curso, para divulgar os serviços de uma clínica estética de um jeito divertido. O jogador atende a cliente **Lana** numa clínica estética e faz 6 procedimentos — massagem, manicure, depilação, bronzeamento, relaxamento hidro e micropigmentação. Cada procedimento é um minigame, e antes de cada um o instrutor **Mab** explica como ele é feito, para que serve e os cuidados de segurança.

![Manicure](Prints/Manicure%202.png)

**A explicação completa do jogo (cada mecânica, com o código e o porquê) está na [Wiki](../../wiki).**

## Como se joga

| Tecla | O que faz |
| --- | --- |
| W, A, S, D | andar pela clínica |
| Mouse | olhar em volta |
| E | começar o minigame (perto do móvel que brilha) |
| Clique | abrir e fechar a lista de procedimentos |
| ESC | pausa e opções |

Cada procedimento só pode ser feito uma vez. Ganhar soma +10 na aprovação da Lana e perder tira 10 (ela começa em 50). Quando os 6 estão feitos, aparece a tela final com a reação dela.

## Os minigames

| Minigame | Objetivo |
| --- | --- |
| Massagem | clicar nos pontos de tensão (bolinhas rosas) e evitar as vermelhas |
| Manicure | pintar 5 unhas com a cor e o desenho que a cliente pediu |
| Depilação | espalhar a cera e puxar as tiras na hora certa |
| Bronzeamento | passar o aerógrafo por igual nas costas, no tom pedido |
| Relaxamento Hidro | escolher o sal certo para o incômodo da cliente e despejar na medida |
| Micropigmentação | desenhar fios de sobrancelha dentro do contorno, com o pigmento pedido |

| | |
| --- | --- |
| ![Massagem](Prints/Massagem%201.png) | ![Depilação](Prints/Depilacao%202.png) |
| ![Hidro](Prints/Hidro%202.png) | ![Micropigmentação](Prints/Micropigmentacao%203.png) |

## Como abrir o projeto

1. Instale o **Unity 6000.5.7f1** (Unity 6) pelo Unity Hub e abra esta pasta como projeto.
2. Três pacotes gratuitos da Unity Asset Store **não estão no repositório**, porque a licença da loja não permite publicá-los. Importe pelo Package Manager (Window → Package Manager → My Assets) depois de adicioná-los à sua conta:
   - **Furniture Mega Pack - Free** (dlgames) — móveis da sala de espera e do banheiro
   - **Casual Plants Lite Pack** (GoGo Creator) — plantas e vasos
   - **Windows And Doors Pack 01** (Mr Andrew Chapman) — janelas
3. Os materiais das plantas vêm feitos para o render antigo; se aparecerem cor-de-rosa, troque o shader deles para *Universal Render Pipeline/Lit*.
4. Abra a cena `Assets/Scenes/Inicio.unity` e aperte Play.

As fotos dos quadros da clínica também ficaram de fora (são fotos de pessoas reais); sem elas, os quadros aparecem vazios.

## Organização

```
Assets/
  Scenes/      Inicio (menu), Clinica, e uma cena por minigame
  Scripts/
    Comum/     peças usadas no jogo todo (MinigameBase, Procedimentos, Sons, Opcoes...)
    Clinica/   jogador, câmera, lista, barra de aprovação, Lana, pausa, tela final
    Menu/      menu inicial e fundo animado
    Minigames/ um script (ou pasta) por minigame
  Resources/Sons/   efeitos sonoros
Prints/        imagens do jogo e o diagrama de classes
```

![Diagrama de classes](Prints/Diagrama%20de%20classes.png)

## Créditos de recursos externos

- Música do menu e da clínica: *Gymnopédie nº 2*, de Erik Satie, no violão de Michael Laucke — domínio público ([Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Satie_Gymnopedie_No_2_performed_by_Michael_Laucke.flac)).
- Fonte Quicksand (Google Fonts, licença SIL Open Font).
- Música dos minigames, efeitos sonoros, desenhos de unha e texturas da clínica: feitos por código para o projeto.
- Modelos (robô, Lana, maca, banheira, armário...): feitos pelo grupo no Blender.
