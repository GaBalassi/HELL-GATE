# HELL GATE

FPS 3D con Unity 6000.6.2f1, Universal Render Pipeline 17.6.0 e AI Navigation 2.0.14.

## Avvio

1. Installare Unity 6000.6.2f1 tramite Unity Hub.
2. Aggiungere questa cartella come progetto e attendere il ripristino dei pacchetti.
3. Aprire `Assets/Scenes/Campaign.unity` e premere Play.
4. Dal menu scegliere **ENTRA NELLA FONDERIA**.

La campagna attraversa Fonderia e Reattore, con due incontri da quattro ondate, rifornimenti di salute e munizioni, raccolta di Brimstone e del sigillo, fino al Custode del Varco. Gli Ashbound attaccano in mischia; gli Ember sparano proiettili bloccati dalle coperture. Il Custode dispone di attacchi anticipati e di una fase con rinforzi.

Cinder e Brimstone consumano munizioni nella campagna. Il giocatore parte con 100 punti salute. Menu, pausa, sconfitta e vittoria gestiscono lo stato della partita; il riavvio ripristina la campagna.

Gli incontri alternano gruppi misti di nemici da mischia e a distanza. I rinforzi sono anticipati da segnali a terra; l'arrivo viene annullato se il giocatore si avvicina al punto segnalato. Sono attivi al massimo sei nemici per incontro e la pausa interrompe anche i rinforzi. Le munizioni possono ricomparire dopo 40 secondi, mentre i rifornimenti di salute sono finiti. Gli ambienti includono travi, tubazioni, passerelle e un portale industriale nella sala finale.

L'illuminazione della campagna include materiali emissivi, bloom e correzione di contrasto e saturazione tramite un volume globale. Le luci calde della fonderia sono state intensificate.

Le superfici metalliche di armi e nemici usano materiali industriali aggiornati. I modelli di Cinder, Ashbound, Ember e Custode hanno bordi smussati. Sono inclusi materiali per cemento e acciaio rivestito, con texture di colore e normali.

## Comandi

- WASD: movimento; mouse: visuale.
- Shift: corsa; Spazio: salto.
- Clic sinistro: sparo.
- 1/2 o rotella: cambio arma dopo aver raccolto Brimstone.
- Esc: pausa nella campagna.
- F6: movimenti ridotti della camera.
- R: riparti dopo sconfitta o vittoria.

La scena `Assets/Scenes/Graybox.unity` rimane disponibile per provare movimento, Cinder con munizioni infinite, cinque bersagli e due Ashbound.

## Prova Fonderia

Dal menu principale scegliere **PROVA FONDERIA**, oppure aprire `Assets/Scenes/CombatLab.unity`. La prova usa Cinder, quattro ondate e sedici nemici, con un massimo di tre nemici attivi. Nel menu della prova è possibile attivare o disattivare il recupero salute per confrontare le due modalità.

Con recupero attivo, colpire il nucleo esposto di un Ember durante la preparazione del tiro interrompe l'attacco e lo marca per tre secondi. Eliminarlo mentre è marcato rilascia una cella che recupera 15 punti salute. La cella richiede vicinanza e percorso libero, non viene consumata a salute piena e scade dopo cinque secondi di gioco; la pausa ne sospende la durata.

A fine prova compaiono durata, colpi, colpi a segno, interruzioni, celle raccolte e danni subiti. Sono disponibili riavvio e ritorno alla campagna.

## Verifiche

Controlli batch tramite Unity:

- `Hellgate.Editor.CoreRecoveryValidation.Run`: nucleo, interruzione, ricompensa, raccolta, coperture, pausa, scadenza e confronto con recupero disattivo.
- `Hellgate.Editor.CombatLabValidation.Run`: sedici nemici, limite tre, vittoria, riavvio, sconfitta e ritorno alla campagna.
- `Hellgate.Editor.LightingValidation.RunBatch`: emissioni, volume globale, bloom, camera HDR, immagini di anteprima e regressioni della campagna.
- `Hellgate.Editor.EncounterPressureValidation.Run`: segnalazione dei rinforzi, pausa, annullamento per prossimità, limite ai nemici attivi e rimpiazzi durante l'ondata.
- `Hellgate.Editor.CampaignValidation.RunBatch`: scena iniziale, riferimenti, incontri, rifornimenti e percorsi NavMesh; include regressioni su movimento, feedback, arma e nemici nella graybox.
- `Hellgate.Editor.CampaignLifecycleValidation.Run`: menu, pausa, munizioni, salute, otto ondate, Brimstone, sigillo, Custode, vittoria, riavvio e sconfitta con progressione pilotata dal controllo.
- `Hellgate.Editor.CampaignCombatValidation.Run`: danno dei proiettili Ember, coperture e carica schivabile del Custode.

Avviare i controlli lifecycle e combat senza `-quit`: terminano autonomamente. L'input fisico, il bilanciamento e la resa audiovisiva richiedono una verifica interattiva.

Sono disponibili soltanto i sorgenti; non è incluso un eseguibile.

Versionare gli asset insieme ai relativi `.meta`. Cache, log e build generate sono esclusi dal repository.
