# HELL GATE

Prototipo FPS con Unity 6000.6.2f1 e Universal Render Pipeline (URP 17.6.0).

## Avvio

1. Installare Unity 6000.6.2f1 tramite Unity Hub.
2. Aggiungere questa cartella come progetto e aprirla.
3. Attendere il ripristino dei pacchetti, incluso AI Navigation 2.0.14 per la navigazione dei nemici.
4. Aprire `Assets/Scenes/Graybox.unity` e premere Play.

L'arena comprende stanze collegate, coperture, una rampa e una piattaforma rialzata. Il giocatore può esplorarla in prima persona, correre, saltare e sparare con Cinder a cinque bersagli di prova e a due Ashbound. Non è ancora presente una campagna.

## Comandi

- WASD: movimento.
- Mouse: visuale.
- Shift: corsa.
- Spazio: salto.
- Clic sinistro tenuto premuto: sparo con Cinder.
- Esc: libera il cursore; clic sinistro: riprende il controllo.
- R dopo la sconfitta: riavvia la scena.
- F6: attiva o disattiva i movimenti ridotti della camera.

Cinder ha munizioni infinite, cadenza limitata e gittata di 80 metri. I bersagli di prova si rompono dopo tre colpi e si ripristinano dopo 2,5 secondi. Pareti e coperture bloccano i colpi. Sono presenti mirino, indicatore di colpo a segno, rinculo visivo, lampo di volata e suoni.

Gli Ashbound inseguono il giocatore sulla NavMesh e attaccano in mischia con un movimento preparatorio. Allontanarsi o ripararsi dietro una parete consente di evitare il colpo. Ogni attacco infligge 20 danni; il giocatore parte con 100 punti salute. Quattro colpi di Cinder eliminano un Ashbound. Alla sconfitta del giocatore i controlli e lo sparo vengono disabilitati; R ripristina salute, posizione e nemici.

Lo sparo distingue impatti sulle superfici, colpi a segno ed eliminazioni con feedback dedicati. I nemici reagiscono ai colpi. La camera applica un rinculo limitato che recupera nel tempo, una lieve variazione del campo visivo durante la corsa e un movimento di atterraggio; F6 riduce questi effetti. Il movimento include frenata più pronta, inversione di direzione e conservazione dello slancio in aria. Il salto accetta una breve tolleranza dopo il bordo e un comando anticipato prima di atterrare, senza consentire doppi salti.

## Verifiche

Con la sola scena Graybox aperta, scegliere `HELLGATE > Validate Graybox` per controllare geometria, collisioni e riferimenti.

Controlli batch tramite Unity:

- `Hellgate.Editor.MovementPolishValidation.RunBatch`: frenata, inversione, controllo in aria, tolleranze del salto e regressione completa di combattimento e movimento.
- `Hellgate.Editor.FeelLifecycleValidation.Run`: due cicli Play/Stop per feedback di sparo, luce di volata, recupero del rinculo e movimenti ridotti della camera.
- `Hellgate.Editor.EnemyValidation.RunBatch`: percorsi NavMesh, preparazione e recupero degli attacchi, danni, schivata, coperture, eliminazione dei nemici e sconfitta del giocatore. Esegue anche i controlli di arma e movimento.
- `Hellgate.Editor.EnemyLifecycleValidation.Run`: due cicli Play/Stop con inseguimento, attacco temporizzato, morte e riavvio tramite input simulato.
- `Hellgate.Editor.WeaponValidation.RunBatch`: riferimenti, camere, cadenza, danni, bersagli, ostacoli, gittata e regressione del movimento.
- `Hellgate.Editor.PlayerLifecycleValidation.Run`: due cicli Play/Stop e input simulato, inclusi gli effetti dello sparo.

Avviare i controlli lifecycle senza `-quit`: terminano autonomamente. L'input fisico, il cursore e la resa audiovisiva richiedono una verifica interattiva.

Sono disponibili soltanto i sorgenti; non è incluso un eseguibile.

Versionare gli asset insieme ai relativi file `.meta`. Cache, log e build generate sono esclusi dal repository.
