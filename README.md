# HELL GATE

Prototipo FPS con Unity 6000.6.2f1 e Universal Render Pipeline (URP 17.6.0).

## Avvio

1. Installare Unity 6000.6.2f1 tramite Unity Hub.
2. Aggiungere questa cartella come progetto e aprirla.
3. Attendere il ripristino dei pacchetti.
4. Aprire `Assets/Scenes/Graybox.unity` e premere Play.

L'arena comprende stanze collegate, coperture, una rampa e una piattaforma rialzata. Il giocatore può esplorarla in prima persona, correre, saltare e sparare con Cinder a cinque bersagli di prova. Non sono ancora presenti nemici o campagna.

## Comandi

- WASD: movimento.
- Mouse: visuale.
- Shift: corsa.
- Spazio: salto.
- Clic sinistro tenuto premuto: sparo con Cinder.
- Esc: libera il cursore; clic sinistro: riprende il controllo.

Cinder ha munizioni infinite, cadenza limitata e gittata di 80 metri. I bersagli si rompono dopo tre colpi e si ripristinano dopo 2,5 secondi. Le pareti e le coperture bloccano i colpi. Sono presenti mirino, indicatore di colpo a segno, rinculo visivo, lampo di volata e suoni.

## Verifiche

Con la sola scena Graybox aperta, scegliere `HELLGATE > Validate Graybox` per controllare geometria, collisioni e riferimenti.

Controlli batch tramite Unity:

- `Hellgate.Editor.WeaponValidation.RunBatch`: riferimenti, camere, cadenza, danni, rottura e ripristino dei bersagli, ostacoli, gittata e regressione del movimento.
- `Hellgate.Editor.PlayerValidation.RunBatch`: movimento, corsa, salto, collisioni e attraversamento della rampa.
- `Hellgate.Editor.PlayerLifecycleValidation.Run`: due cicli Play/Stop e input simulato, inclusi gli effetti dello sparo. Avviare senza `-quit`: il controllo termina autonomamente.

L'input fisico, il cursore e la resa audiovisiva richiedono una verifica interattiva.

Sono disponibili soltanto i sorgenti; non è incluso un eseguibile.

Versionare gli asset insieme ai relativi file `.meta`. Cache, log e build generate sono esclusi dal repository.
