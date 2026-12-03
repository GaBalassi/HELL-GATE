# HELL GATE

FPS 3D con Unity 6000.6.2f1, Universal Render Pipeline 17.6.0 e AI Navigation 2.0.14.

## Avvio

1. Installare Unity 6000.6.2f1 tramite Unity Hub.
2. Aggiungere questa cartella come progetto e attendere il ripristino dei pacchetti.
3. Aprire `Assets/Scenes/Campaign.unity` e premere Play.
4. Dal menu scegliere **ENTRA NELLA FONDERIA**.

La campagna attraversa Fonderia e Reattore, con due incontri da tre ondate, rifornimenti di salute e munizioni, raccolta di Brimstone e del sigillo, fino al Custode del Varco. Gli Ashbound attaccano in mischia; gli Ember sparano proiettili bloccati dalle coperture. Il Custode dispone di attacchi anticipati e di una fase con rinforzi.

Cinder e Brimstone consumano munizioni nella campagna. Il giocatore parte con 100 punti salute. Menu, pausa, sconfitta e vittoria gestiscono lo stato della partita; il riavvio ripristina la campagna.

## Comandi

- WASD: movimento; mouse: visuale.
- Shift: corsa; Spazio: salto.
- Clic sinistro: sparo.
- 1/2 o rotella: cambio arma dopo aver raccolto Brimstone.
- Esc: pausa nella campagna.
- F6: movimenti ridotti della camera.
- R: riparti dopo sconfitta o vittoria.

La scena `Assets/Scenes/Graybox.unity` rimane disponibile per provare movimento, Cinder con munizioni infinite, cinque bersagli e due Ashbound.

## Verifiche

Controlli batch tramite Unity:

- `Hellgate.Editor.CampaignValidation.RunBatch`: scena iniziale, riferimenti, incontri, rifornimenti e percorsi NavMesh; include regressioni su movimento, feedback, arma e nemici nella graybox.
- `Hellgate.Editor.CampaignLifecycleValidation.Run`: menu, pausa, munizioni, salute, sei ondate, Brimstone, sigillo, Custode, vittoria, riavvio e sconfitta con progressione pilotata dal controllo.
- `Hellgate.Editor.CampaignCombatValidation.Run`: danno dei proiettili Ember, coperture e carica schivabile del Custode.

Avviare i controlli lifecycle e combat senza `-quit`: terminano autonomamente. L'input fisico, il bilanciamento e la resa audiovisiva richiedono una verifica interattiva.

Sono disponibili soltanto i sorgenti; non è incluso un eseguibile.

Versionare gli asset insieme ai relativi `.meta`. Cache, log e build generate sono esclusi dal repository.
