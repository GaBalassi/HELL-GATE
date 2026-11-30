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

Cinder ha munizioni infinite, cadenza limitata e gittata di 80 metri. I bersagli di prova si rompono dopo tre colpi e si ripristinano dopo 2,5 secondi. Pareti e coperture bloccano i colpi. Sono presenti mirino, indicatore di colpo a segno, rinculo visivo, lampo di volata e suoni.

Gli Ashbound inseguono il giocatore sulla NavMesh e attaccano in mischia con un movimento preparatorio. Allontanarsi o ripararsi dietro una parete consente di evitare il colpo. Ogni attacco infligge 20 danni; il giocatore parte con 100 punti salute. Quattro colpi di Cinder eliminano un Ashbound. Alla sconfitta del giocatore i controlli e lo sparo vengono disabilitati; R ripristina salute, posizione e nemici.

## Verifiche

Con la sola scena Graybox aperta, scegliere `HELLGATE > Validate Graybox` per controllare geometria, collisioni e riferimenti.

Controlli batch tramite Unity:

- `Hellgate.Editor.EnemyValidation.RunBatch`: percorsi NavMesh, preparazione e recupero degli attacchi, danni, schivata, coperture, eliminazione dei nemici e sconfitta del giocatore. Esegue anche i controlli di arma e movimento.
- `Hellgate.Editor.EnemyLifecycleValidation.Run`: due cicli Play/Stop con inseguimento, attacco temporizzato, morte e riavvio tramite input simulato.
- `Hellgate.Editor.WeaponValidation.RunBatch`: riferimenti, camere, cadenza, danni, bersagli, ostacoli, gittata e regressione del movimento.
- `Hellgate.Editor.PlayerLifecycleValidation.Run`: due cicli Play/Stop e input simulato, inclusi gli effetti dello sparo.

Avviare i controlli lifecycle senza `-quit`: terminano autonomamente. L'input fisico, il cursore e la resa audiovisiva richiedono una verifica interattiva.

Sono disponibili soltanto i sorgenti; non è incluso un eseguibile.

Versionare gli asset insieme ai relativi file `.meta`. Cache, log e build generate sono esclusi dal repository.
