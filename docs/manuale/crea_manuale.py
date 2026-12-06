from pathlib import Path
import math, json
from xml.sax.saxutils import escape
from reportlab.pdfgen import canvas
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import Paragraph
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.utils import ImageReader
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'output/pdf/Manuale_SRC-X1F_Italiano_4.1.0.pdf'
pdfmetrics.registerFont(TTFont('Segoe',r'C:\Windows\Fonts\segoeui.ttf'))
pdfmetrics.registerFont(TTFont('SegoeB',r'C:\Windows\Fonts\segoeuib.ttf'))
pdfmetrics.registerFontFamily('Segoe',normal='Segoe',bold='SegoeB',italic='Segoe',boldItalic='SegoeB')
W,H=595.276,841.89
INK='#152638'; BLUE='#007D97'; LIGHT='#EEF5F8'; ORANGE='#A34C00'
c=canvas.Canvas(str(OUT),pagesize=(W,H),pageCompression=1)
c.setTitle('SRC-X1F - Manuale illustrato italiano - GUI 4.1.0')
c.setAuthor('SRC-X1F | Documentazione del progetto')
page_no=0; titles=[]; y=0
def para(text,x,y,w,size=11,color=INK,bold=False):
    p=Paragraph(text,ParagraphStyle('p',fontName='SegoeB' if bold else 'Segoe',fontSize=size,leading=size*1.4,textColor=colors.HexColor(color),spaceAfter=0))
    _,h=p.wrap(w,1000);p.drawOn(c,x,y-h);return h
def text(t,size=11,bold=False,color=INK):
    global y
    h=para(t,42,y,W-84,size,color,bold);y-=h+12
    if y<61:raise RuntimeError(f'Overflow page {page_no}: {t[:50]} y={y}')
def start(title,kicker='GUIDA PASSO PASSO'):
    global page_no,y
    if page_no:c.showPage()
    page_no+=1;titles.append(title)
    c.bookmarkPage(f'p{page_no}');c.addOutlineEntry(title,f'p{page_no}',0)
    c.setFillColor(colors.HexColor(BLUE));c.rect(0,H-9,W,9,fill=1,stroke=0)
    para('SRC-X1F  /  MANUALE ITALIANO',42,H-26,400,9,BLUE,True)
    para(kicker,42,H-60,510,9,BLUE,True)
    h=para(title,42,H-80,510,25,INK,True);y=H-80-h-19
    c.setStrokeColor(colors.HexColor('#D4DFE6'));c.line(42,46,W-42,46)
    para('GUI 4.1.0  |  V1 / V2 / V3 - firmware 1.0  |  26 ottobre 2026',42,34,460,8,'#566A7C')
    para(str(page_no),W-65,35,25,9,BLUE,True)
def steps(items):
    global y
    for i,(head,body) in enumerate(items,1):
        c.setFillColor(colors.HexColor(BLUE));c.circle(53,y-10,11,fill=1,stroke=0)
        para(str(i),49,y-3,12,10,'#FFFFFF',True)
        hh=para(head,74,y,W-116,12,INK,True)
        hb=para(body,74,y-hh-4,W-116,11)
        y-=hh+hb+19
        if y<64:raise RuntimeError(f'Overflow steps page {page_no}: {y}')
def box(head,body,warn=False):
    global y
    hh=para_measure(head,W-110,11);hb=para_measure(body,W-110,10.5);h=hh+hb+29
    c.setFillColor(colors.HexColor('#FFF3E8' if warn else LIGHT));c.roundRect(42,y-h,W-84,h,8,fill=1,stroke=0)
    para(head,55,y-10,W-110,11,ORANGE if warn else BLUE,True)
    para(body,55,y-15-hh,W-110,10.5)
    y-=h+14
    if y<61:raise RuntimeError(f'Overflow box page {page_no}: {y}')
def para_measure(t,w,s):
    return Paragraph(t,ParagraphStyle('m',fontName='Segoe',fontSize=s,leading=s*1.4)).wrap(w,1000)[1]
def shot(name,crop=None,height=200,marks=(),caption=True,asset=False):
    global y
    path=ROOT/('installer/assets' if asset else 'artifacts/tests')/name
    im=Image.open(path);iw,ih=im.size
    if crop is None:crop=(0,0,iw,ih)
    l,t,r,b=crop;cw,ch=r-l,b-t
    scale=min((W-84)/cw,height/ch);dw,dh=cw*scale,ch*scale;x=42+(W-84-dw)/2;bottom=y-dh
    c.saveState();p=c.beginPath();p.rect(x,bottom,dw,dh);c.clipPath(p,stroke=0)
    c.drawImage(ImageReader(im),x-l*scale,bottom-(ih-b)*scale,width=iw*scale,height=ih*scale,mask='auto');c.restoreState()
    for n,px,py,dx,dy in marks:
        tx=x+(px-l)*scale;ty=bottom+(b-py)*scale;sx=tx+dx;sy=ty+dy
        c.setStrokeColor(colors.HexColor('#FFAF35'));c.setLineWidth(2);c.line(sx,sy,tx,ty)
        a=math.atan2(ty-sy,tx-sx)
        for da in [-.45,.45]:c.line(tx,ty,tx-8*math.cos(a+da),ty-8*math.sin(a+da))
        c.setFillColor(colors.HexColor('#FFAF35'));c.circle(sx,sy,10,fill=1,stroke=0);para(str(n),sx-3.6,sy+7,15,10,INK,True)
    y=bottom-8
    if caption:
        h=para('Schermata GUI 4.1.0 in modalità dimostrativa: valori e porte sono esempi.',42,y,W-84,8,'#596B7B');y-=h+14
def flow(labels):
    global y
    n=len(labels);gap=14;bw=(W-84-gap*(n-1))/n;bh=64
    for i,label in enumerate(labels):
        x=42+i*(bw+gap);c.setFillColor(colors.HexColor(LIGHT));c.roundRect(x,y-bh,bw,bh,7,fill=1,stroke=0);para(label,x+9,y-12,bw-18,11,INK,True)
        if i<n-1:
            c.setStrokeColor(colors.HexColor(BLUE));c.setLineWidth(1.5);c.line(x+bw+2,y-bh/2,x+bw+gap-2,y-bh/2);c.line(x+bw+gap-6,y-bh/2+4,x+bw+gap-2,y-bh/2);c.line(x+bw+gap-6,y-bh/2-4,x+bw+gap-2,y-bh/2)
    y-=bh+19
def page(title,intro,items,image=None,crop=None,height=190,marks=(),note=None,warn=False):
    start(title);text(intro)
    if image:shot(image,crop,height,marks)
    steps(items)
    if note:box(*note,warn=warn)

start('Dalla scatola alla pista','IL MANUALE ILLUSTRATO DELLA TUA PEDALIERA')
text('SRC-X1F ESPORTS',22,True,BLUE)
text('Installazione, firmware, taratura, uso nei giochi e soluzione dei problemi. Un percorso completo, in italiano, per chi parte da zero.',14)
shot('pedals-original.jpg',height=285,caption=False,asset=True)
flow(['1  Installa<br/>il programma','2  Prepara<br/>e calibra','3  Verifica<br/>e guida'])
box('Tre PCB, un solo programma','V1-1.0: scheda grigia. V2-1.0: Nano + Leonardo. V3-1.0: Leonardo + Leonardo. GUI di riferimento: 4.1.0.')
text('Le immagini della GUI mostrano il programma reale con dati dimostrativi. Le procedure non costituiscono un collaudo fisico delle tre PCB. Prima di alimentare il motore, leggi i controlli di pagina 4.',10)

start('Scegli il tuo percorso','INDICE CLICCABILE')
for label,pn in [('Prima di iniziare: parole semplici e controlli',3),('Riconoscere V1, V2 e V3',5),('Installare il programma e trovare la porta USB',6),('Primo avvio e riconoscimento della scheda',8),('Firmware V1 - grigia',9),('Firmware V2 - Nano + Leonardo',10),('Firmware V3 - due Leonardo',11),('Collegarsi e leggere la schermata',12),('Calibrare i tre pedali',13),('Scegliere la sorgente del freno',16),('Curve, zone morte e filtro',17),('Salvare e verificare in Windows',18),('Configurare un gioco',20),('Provare e configurare la vibrazione',21),('iRacing e SimHub',23),('Uso quotidiano',27),('Risolvere i problemi',28),('Aggiornamenti, assistenza e riferimenti',32)]:
    c.linkRect('',f'p{pn}',(42,y-22,W-42,y+3),relative=0,thickness=0)
    h=para(label,42,y,440,11);para(str(pn),W-73,y,30,11,BLUE,True);y-=h+12
box('È la prima volta?','Leggi le pagine 3-8, poi SOLO la pagina firmware della tua famiglia (9, 10 oppure 11). Prosegui da pagina 12. Se la pedaliera è già pronta, controlla la versione prima di aggiornare.')

page('Le parole che ti servono','Non occorre saper programmare. Questi termini spiegano cosa stai facendo.',[
('GUI: il programma sul PC','È la finestra SRC-X1F. Serve a regolare, salvare e controllare la pedaliera.'),
('Firmware: il programma dentro la scheda','Si carica dalla pagina FIRMWARE della GUI. Rimane nella scheda anche dopo aver spento il PC. Non è necessario ricaricarlo a ogni utilizzo.'),
('HID: i pedali visti da Windows','È il controller che invia gas, freno e frizione al gioco. Nelle V2 e V3 è il Leonardo dedicato ai pedali.'),
('COM: il nome della porta di comunicazione','Windows può chiamarla COM5, COM7 o in un altro modo. I numeri in questo manuale sono esempi: scegli la porta che compare sul TUO PC.'),
('EEPROM, RAW e telemetria','EEPROM è la memoria permanente della taratura. RAW è la lettura grezza del sensore. Telemetria è il flusso di dati del gioco o dei pedali, visualizzato in tempo reale.')],note=('Due alimentazioni, due compiti','L’USB alimenta l’elettronica e comunica con il PC. L’alimentazione motore a 12 V serve alla vibrazione. Non collegare 12 V a USB o ingressi sensori.'))

page('Prima di collegare: controllo obbligatorio','Le PCB ricevute sono prototipi con punti elettrici ancora da validare. Le istruzioni d’uso del motore valgono dopo la conferma di chi ha costruito o collaudato la scheda.',[
('Per installazione, firmware e prima taratura: 12 V scollegati','Metti la pedaliera in posizione stabile. Non aprire connettori alimentati e non spostare jumper durante l’uso.'),
('V2: chiedi conferma della gestione delle due USB','Nel file PCB le due alimentazioni USB a 5 V sono unite. Per la prima programmazione collega una sola USB alla volta, senza 12 V. L’uso simultaneo delle due USB richiede una soluzione di alimentazione approvata dal costruttore.'),
('V2 e V3: serve una verifica dell’analogica','Sono presenti punti da verificare nell’alimentazione HX711 e nel guadagno INA333. In V2 va controllata anche la linea 3,3 V se FT232RL e AMS1117 sono entrambi montati. Una lettura che sembra funzionare non dimostra la correttezza elettrica.'),
('Motore: prima le protezioni, poi il test','V1 richiede verifica del pilotaggio IRF3205 e delle protezioni del carico; V2 delle protezioni e dello stato del driver all’avvio. In V3 è presente un diodo, ma la portata va confermata per il motore utilizzato.')],note=('Se non hai questa conferma, fermati prima della prova motore','Non modificare cavi USB, piste o componenti seguendo tentativi. Chiedi al fornitore il collaudo dell’esemplare e la configurazione di alimentazione corretta. Le verifiche software non sostituiscono queste verifiche.',),warn=True)

start('Quale scheda possiedi?','IDENTIFICAZIONE FISICA')
text('Scegli la famiglia guardando la scheda o la documentazione del costruttore. Il solo nome “Leonardo” in Windows non basta per scegliere V2 o V3.')
for title,labels,body in [
('V1-1.0 - scheda grigia',['Gas A0<br/>Frizione A1','Leonardo /<br/>Pro Micro','HID + motore<br/>D10'], 'Un controller USB. Cella di carico tramite HX711: DT D2, SCK D3. HX711 a 80 Hz. Non usa ADS1115 per gas e frizione.'),
('V2-1.0 - Nano + Leonardo',['Sensori<br/>ADS / HX711','Leonardo<br/>pedali HID','Nano<br/>motore D9'],'Due controller diversi. Gas AIN0, frizione AIN1. Freno: HX711 D4/D5 oppure INA333 su AIN2. SDA D2, SCL D3 sul Leonardo.'),
('V3-1.0 - Leonardo + Leonardo',['Sensori<br/>ADS / HX711','Leonardo<br/>USB_HID','Leonardo<br/>USB_MOTOR D9'],'Due Leonardo con ruoli distinti. Letture pedali come V2; il secondo Leonardo gestisce solo la vibrazione. Non scambiare USB_HID e USB_MOTOR.')]:
    text(title,14,True,BLUE);flow(labels);text(body,10.5)
box('Schema funzionale, non istruzione di cablaggio','La posizione e il verso dei connettori non sono rappresentati. I pin dei connettori pedali differiscono fra V1 e V2/V3: non scambiare i cablaggi fra le famiglie.')

page('Installa SRC-X1F','Occorrono un PC Windows a 64 bit, un cavo USB dati per ogni controller previsto e il pacchetto di installazione ricevuto da una fonte verificata. Windows 11 è consigliato; il setup della GUI accetta Windows 10.',[
('Apri il file di installazione','Se è dentro uno ZIP, estrai prima i file. Avvia SRC-X1F-ESPORTS-Unificato-4.1.0-Setup.exe, nella cartella bin del pacchetto. Conferma la richiesta di Windows solo dopo aver verificato l’origine del file.'),
('Scegli Italiano e continua','Segui la procedura guidata, lascia la cartella proposta se non hai esigenze particolari e scegli se creare il collegamento sul desktop. Non servono Arduino IDE o una compilazione manuale.'),
('Decidi se installare anche il plugin SimHub','Chiudi SimHub prima di installare il plugin. Se lo usi già, seleziona la cartella che contiene SimHubWPF.exe. Se non lo hai ancora, lascia disattivata l’installazione del plugin: puoi completarla più avanti, a pagina 24.'),
('Completa e avvia il programma','Al termine usa il collegamento SRC-X1F. La lingua si può cambiare in IMPOSTAZIONI. Per il primo avvio lascia scollegati i 12 V del motore.')],note=('Risultato atteso','Si apre una finestra con CALIBRAZIONE PEDALI, ABS E BLOCCAGGIO RUOTE, FIRMWARE e IMPOSTAZIONI. “Disconnesso” prima di scegliere una porta è normale.'))

start('Trova la porta giusta','USB E GESTIONE DISPOSITIVI')
text('Usa un cavo che trasmette dati. Un cavo solo di ricarica può accendere i LED senza far comparire alcuna porta nel PC.')
flow(['USB scollegata<br/>Guarda l’elenco','Collega UNA<br/>scheda','La nuova COM<br/>è quella scheda'])
steps([('Apri l’elenco delle porte','In Windows fai clic destro sul pulsante Start, apri Gestione dispositivi e cerca “Porte (COM e LPT)”. Annota le porte già presenti.'),('Collega il controller da identificare','Attendi qualche secondo. Osserva quale nuova porta compare. Scollegalo una volta per verificare che proprio quella voce scompaia, poi ricollegalo.'),('Segna il ruolo sul cavo','Per V2/V3 annota separatamente “pedali HID” e “motore”. Identifica un controller alla volta. Nella GUI premi “Cerca schede” o aggiorna l’elenco per vedere la porta attuale.'),('Se non compare nulla','Prova un’altra presa USB diretta e un altro cavo dati. Se Gestione dispositivi segnala un dispositivo sconosciuto, consulta pagina 28. Non scegliere una COM Bluetooth a caso.')])
box('Esempio da non copiare','Sul tuo PC il Leonardo potrebbe essere COM7 e il Nano COM9; su un altro PC i numeri saranno diversi. Anche dopo il caricamento firmware la COM può cambiare.')

page('Primo avvio: scegli la famiglia','La tendina in alto stabilisce il percorso di caricamento firmware. Con un firmware recente, la GUI legge poi la famiglia dal controller HID collegato.',[
('Se il firmware è vecchio o assente, scegli manualmente','Apri “Tipo di scheda” e seleziona V1-1.0, V2-1.0 oppure V3-1.0 in base alla PCB reale. Poi segui pagina 9, 10 oppure 11.'),
('Se il firmware è già aggiornato, collega il controller HID','Scegli la sua COM nella barra superiore e premi CONNETTI. La GUI legge l’identità del firmware e aggiorna la famiglia riconosciuta.'),
('Controlla versione e ruolo','In FIRMWARE verifica l’identità dei pedali; nelle schede a due controller verifica anche l’identità motore. Il motore deve appartenere alla stessa famiglia dei pedali.')],image='identity-v2.png',crop=(0,0,1366,175),height=105,marks=[(1,250,32,80,-5),(2,1020,85,-35,20)],note=('Cosa riconosce davvero il programma','Il riconoscimento descrive il firmware caricato. Se carichi il firmware di una famiglia sbagliata, il software non può scoprire da solo come è costruito il PCB.'))

page('Carica il firmware della V1','Solo scheda grigia: un unico caricamento prepara sia i pedali HID sia la vibrazione su D10.',[
('Prepara il collegamento','Scollega i 12 V. Collega l’USB della grigia. Chiudi giochi, monitor seriali e altre applicazioni che usano la stessa porta. Se era già connessa alla GUI, disconnettila prima di selezionare il caricamento.'),
('Scegli V1 e apri FIRMWARE','Nella scheda di caricamento dei pedali scegli la COM verificata e spunta la conferma della porta. Premi “Carica V1-1.0 · pedali HID”. Non serve un secondo firmware motore.'),
('Aspetta il completamento e la verifica','Non staccare l’USB. Il programma riavvia il controller per entrare nel caricatore e può rilevare una COM temporanea diversa. Aspetta l’esito positivo nel registro.'),
('Ricollegati e controlla','Aggiorna le porte, scegli quella dei pedali e premi CONNETTI. Verifica V1-1.0 e prosegui con la calibrazione da pagina 12.')],image='gray-tab-2-1920.png',crop=(405,275,1515,665),height=175,note=('Se il caricamento fallisce','Non provare firmware V2 o V3. Leggi il messaggio finale e segui pagina 29. La protezione della memoria di avvio non è una procedura di riparazione hardware.'))

page('Carica i due firmware della V2','Nano + Leonardo: servono due caricamenti distinti. In questa prima preparazione usa una sola USB alla volta e lascia scollegati i 12 V.',[
('Prima il Leonardo dei pedali','Collega soltanto il Leonardo. Seleziona V2-1.0 e apri FIRMWARE. Nel riquadro sinistro scegli la sua COM, spunta la conferma e premi “Carica V2-1.0 · pedali HID”. Attendi la verifica positiva.'),
('Poi il Nano della vibrazione','Scollega l’USB del Leonardo. Collega soltanto il Nano. Aggiorna con “Cerca schede”; nel riquadro Nano scegli la sua COM e confermala. Premi “Carica V2-1.0 · vibrazione”.'),
('Vecchio bootloader: solo se è quello del tuo Nano','La casella “Nano con vecchio bootloader (57600 baud)” riguarda soltanto il Nano. Se il caricamento normale fallisce e la scheda usa quel caricatore, riprova con la casella attiva. Non serve sui Leonardo.'),
('Concludi con il controllo delle identità','Entrambi i firmware devono risultare V2-1.0. Per collegare insieme le due USB durante l’uso, deve essere già approvata la gestione delle alimentazioni descritta a pagina 4.')],image='nano-tab-2-1920.png',crop=(410,374,1510,660),height=150,marks=[(1,680,550,-45,25),(2,1250,610,-45,25)],note=('Non scambiare le destinazioni','Il firmware pedali va al Leonardo; quello vibrazione va al Nano. Non usare il firmware motore della V3.',),warn=True)

page('Carica i due firmware della V3','Leonardo + Leonardo: i due microcontrollori si assomigliano, ma hanno compiti diversi. Identifica le prese sulla PCB prima di iniziare.',[
('Programma USB_HID','Con 12 V scollegati, collega la porta USB_HID. Seleziona V3-1.0. In FIRMWARE usa il riquadro pedali HID, scegli la COM verificata, confermala e carica “V3-1.0 · pedali HID”.'),
('Programma USB_MOTOR','Per evitare scambi puoi scollegare USB_HID, collegare solo USB_MOTOR e aggiornare le porte. Nel riquadro del Leonardo motore scegli la sua COM, confermala e carica “V3-1.0 · vibrazione”.'),
('Attendi entrambi gli esiti positivi','Per ogni caricamento aspetta la fine della verifica. La casella per il vecchio bootloader Nano non riguarda questa famiglia.'),
('Controlla i due ruoli','Ricollega come previsto dall’hardware validato. La GUI deve mostrare V3-1.0 per HID e motore. Se un ruolo è sbagliato, torna al relativo caricamento: non cambiare famiglia per nascondere l’errore.')],image='dual-tab-2-1920.png',crop=(410,374,1510,660),height=150,note=('Aiutati con due etichette','Scrivi “HID / PEDALI” e “MOTORE” sui cavi. Non basarti sulla posizione delle COM nell’elenco: l’ordine può cambiare.'))

page('Collega i pedali e orientati','Dopo il firmware, lascia ancora spento il motore. Ora devi verificare che arrivino letture reali dai sensori.',[
('Connetti il controller HID','Scegli la COM dei pedali nella barra in alto e premi CONNETTI. Se non compare, aggiorna l’elenco. Se la connessione non riesce, usa pagina 28.'),
('Apri CALIBRAZIONE PEDALI','I tre riquadri sono FRIZIONE, FRENO e ACCELERATORE. Muovi un pedale alla volta e osserva la lettura RAW del riquadro corrispondente.'),
('Usa grafico e debug per capire cosa accade','Il grafico sotto i pedali mostra la telemetria reale quando la scheda invia dati. Il debug raccoglie collegamenti, avvisi ed errori. “Ferma grafico” blocca la visualizzazione: non è una taratura.'),
('Non salvare finché non hai verificato tutti i pedali','Un’uscita 0% da sola non prova che il sensore funzioni: controlla prima che il RAW cambi. Poi calibra ogni pedale.')],image='nano-tab-0-1920.png',crop=(448,184,1473,988),height=215,note=('Le tre direzioni Windows','Acceleratore = Rx; freno = Ry; frizione = Rz. La GUI mostra percentuali, mentre l’uscita HID ha intervallo fisso 0-32767.'))

page('Prima taratura: cosa devi ottenere','La taratura insegna alla pedaliera due posizioni: pedale rilasciato e massima pressione/corsa che vuoi usare davvero.',[
('Controlla il valore RAW','Premi e rilascia lentamente il pedale. Il valore deve variare in modo coerente. Può aumentare oppure diminuire: non copiare numeri trovati in una schermata.'),
('Riposo significa piede sollevato','Non appoggiare il piede mentre registri il minimo. Per il freno attendi che la cella sia stabile e non abbia carichi esterni.'),
('Pieno significa massimo utilizzabile','Sul gas e sulla frizione raggiungi la corsa utile prevista dalla meccanica. Sul freno scegli una pressione massima comoda, ripetibile e compatibile con la pedaliera fissata.'),
('Parti con una risposta semplice','Per la prima prova usa curva lineare. Non tentare di correggere un sensore guasto con zone morte enormi o filtri forti. Le regolazioni fini arrivano a pagina 17.')],image='nano-tab-0-1920.png',crop=(797,187,1120,440),height=200,marks=[(1,1060,207,-40,-30),(2,945,412,45,25)],note=('Numeri diversi sono normali','V1 legge gas/frizione con ADC diretto; V2/V3 con ADS1115. HX711 ha un altro intervallo ancora. I valori di esempio non sono una taratura universale.'))

page('Taratura manuale: MIN e MAX','Ripeti questa procedura su ciascun riquadro. Inizia dal gas, passa alla frizione e termina con il freno.',[
('Rilascia completamente il pedale e premi MIN','La GUI prende la lettura attuale come estremo di riposo. Il pulsante è accanto al campo CALIBRAZIONE MIN.'),
('Premi fino al massimo desiderato e premi MAX','Mantieni il pedale nella posizione scelta mentre fai clic sul pulsante MAX del suo riquadro. Per il freno usa la pressione che desideri associare al 100%.'),
('Rilascia e premi di nuovo, lentamente','A riposo deve tornare vicino a 0%; al massimo deve raggiungere 100%. A metà deve muoversi progressivamente, senza scatti anomali.'),
('Se qualcosa è sbagliato, ripeti prima di salvare','Se MIN e MAX coincidono o l’escursione è insufficiente, controlla sensore e collegamenti. Se la direzione è errata, verifica gli estremi e l’opzione Inverti: non applicare due inversioni insieme.')],image='nano-tab-0-1920.png',crop=(800,387,1118,443),height=105,marks=[(1,942,416,-40,15),(2,1098,416,-35,15)],note=('Il clic si fa mentre tieni la posizione','Puoi farti aiutare da una seconda persona o sistemare il mouse a portata di mano. Non sollevare il piede prima di aver acquisito MAX.'))

start('Taratura automatica: servono due clic','AUTO-CALIBRATE 1-CLICK: COME USARLO DAVVERO')
text('Il pulsante contiene “1-CLICK”, ma la registrazione si avvia con un clic e si conclude con un secondo clic. Il programma osserva il movimento fra questi due momenti.')
flow(['1° clic<br/>Pedale libero','Muovi il pedale<br/>fino al pieno','2° clic<br/>Concludi'])
shot('nano-tab-0-1920.png',(803,535,1118,622),125,[(1,955,607,0,28)])
steps([('Con il pedale rilasciato, premi AUTO-CALIBRATE','La scritta cambia e chiede di premere a fondo e fare clic per concludere. Da quel momento la GUI registra gli estremi rilevati.'),('Fai almeno un movimento completo','Premi e rilascia in modo controllato. Poi raggiungi di nuovo il massimo utile e, tenendolo, premi il pulsante per terminare.'),('Controlla il risultato, poi ripeti sugli altri pedali','Rilascia e verifica 0%; premi e verifica 100%. Se compare “Escursione insufficiente”, la taratura precedente viene conservata: verifica il RAW e ripeti con una corsa maggiore.')])
box('Dopo la taratura automatica','Controlla anche le zone morte impostate e il comportamento reale. L’automatismo non ripara una sorgente assente o satura. Salva in EEPROM soltanto dopo aver verificato tutti e tre i pedali.')

start('Freno: HX711 oppure INA333?','V2 E V3 - SORGENTI CON TARATURE SEPARATE')
text('In IMPOSTAZIONI trovi “Sorgente lettura FRENO”. Questa scelta riguarda solo il freno; gas e frizione rimangono sui loro ingressi.')
flow(['V1 grigia<br/>Solo HX711','V2 / V3<br/>HX711 oppure INA','Dopo il cambio<br/>Ricalibra freno'])
steps([('Nella V1 non devi scegliere','La lettura è fissa su HX711, a 80 Hz. Gas e frizione sono direttamente su A0 e A1. La selezione alternativa è disabilitata.'),('Nella V2/V3 scegli il percorso realmente cablato','HX711 legge la cella dedicata; INA333 + ADS1115 legge l’uscita dell’amplificatore su AIN2. Se una sorgente non dà un RAW variabile, non procedere con una taratura fittizia.'),('Calibra il freno per ciascuna sorgente usata','Il software conserva tarature separate per HX711 e INA333. Dopo ogni cambio verifica il nome della sorgente, acquisisci MIN/MAX se non l’hai mai fatto e salva la configurazione.'),('V2: rispetta la configurazione fisica confermata','Le coppie J1I e J2H risultano già collegate sull’esemplare descritto. J4R resta aperta: era un punto di misura RG-RG. Non chiuderla per “attivare” INA333 e non spostare jumper sotto tensione.')])
box('La scelta nella GUI non risolve problemi elettrici','Nella V2 i ponti di alimentazione della cella richiedono la verifica riportata a pagina 4. Il cambio sorgente è un comando software, non un isolamento dei due circuiti.',True)

page('Affina la risposta, una cosa alla volta','Fai queste regolazioni soltanto dopo una buona taratura. Dopo ogni cambiamento premi e rilascia il pedale per valutarne l’effetto.',[
('Zona morta iniziale','Ignora una piccola parte vicino al riposo. Aumentala soltanto quanto basta per evitare un comando involontario a piede sollevato.'),
('Zona morta finale','Permette di raggiungere il 100% un poco prima del massimo acquisito. Troppa zona finale riduce la parte di corsa utile.'),
('Curva e Gamma','Lineare è il punto di partenza. Le altre curve cambiano il rapporto fra pressione/corsa e uscita: guarda il grafico e scegli in base alla guida. Nel campo Gamma usa il punto decimale, per esempio 1.20.'),
('Inverti e filtro EMA','Inverti cambia il verso dell’uscita: usalo solo se necessario dopo aver verificato gli estremi. EMA attenua le oscillazioni; un valore di alpha più basso filtra di più ma rende la risposta più lenta. Aggiungi filtro solo se serve.')],image='nano-tab-0-1920.png',crop=(804,446,1116,589),height=175,marks=[(1,950,475,65,10),(2,950,516,65,8),(3,950,549,60,-3),(4,1030,575,-65,0)],note=('Salva le modifiche che vuoi mantenere','I parametri dei pedali vanno salvati nella scheda con SALVA IN EEPROM. Una taratura stabile e lineare è preferibile a molte correzioni sovrapposte.'))

page('Salva: nella scheda e sul PC','Ci sono due salvataggi diversi. Per non perdere il lavoro, usali entrambi dopo aver controllato la taratura.',[
('SALVA IN EEPROM: rende permanente la taratura','Con la scheda HID collegata, premi il pulsante giallo in alto e attendi l’esito. È il salvataggio che permette alla pedaliera di ricordare le impostazioni dopo lo spegnimento.'),
('SALVA: crea una copia del profilo sul PC','Usa il pulsante SALVA accanto ad APRI. Scegli un nome chiaro, ad esempio V2_HX711_26-10-2026, e conserva il file in una cartella che sai ritrovare.'),
('APRI: recupera un profilo compatibile','Prima verifica famiglia, sensori e sorgente freno. Non riutilizzare alla cieca un profilo di un’altra pedaliera o di un’altra sorgente. Dopo il caricamento controlla tutti gli assi e salva in EEPROM se vuoi renderlo permanente.'),
('Verifica dopo un riavvio','Scollega e ricollega l’USB quando non ci sono operazioni in corso. Riconnetti la GUI e controlla di nuovo 0%, progressività e 100%. Il file sul PC da solo non prova che la scheda abbia memorizzato tutto.')],image='nano-tab-0-1920.png',crop=(1594,65,1896,112),height=95,marks=[(1,1661,89,0,11),(2,1798,89,0,11)],note=('DEFAULT non è un backup','DEFAULT ripristina valori iniziali e richiede una nuova verifica/taratura. Non usarlo come tentativo generico prima di aver salvato il tuo profilo.'))

start('Controlla la pedaliera in Windows','PRIMA DI APRIRE IL GIOCO')
text('Questa prova separa il funzionamento dei pedali dalle impostazioni del simulatore. Se gli assi non funzionano qui, la configurazione del gioco non li può riparare.')
flow(['Win + R<br/>Scrivi joy.cpl','Seleziona<br/>la pedaliera','Proprietà<br/>Prova gli assi'])
steps([('Apri Controller di gioco','Nella GUI, pagina FIRMWARE, premi “Controller di gioco Windows”. In alternativa premi Windows + R, scrivi joy.cpl e premi Invio.'),('Apri le proprietà del controller HID','Seleziona la pedaliera SRC e apri Proprietà. Il controller motore separato non deve essere usato per assegnare gli assi.'),('Muovi un solo pedale alla volta','Verifica acceleratore Rx, freno Ry e frizione Rz. Ogni asse deve cambiare da solo, tornare al riposo e raggiungere il massimo. L’aspetto della finestra Windows può variare.'),('Se fallisce, torna alla GUI','Se il RAW non cambia: sensore o connessione. Se RAW cambia ma l’uscita no: taratura o impostazioni. Se in Windows funziona: passa al gioco, pagina 20.')])
box('Evita una doppia calibrazione involontaria','La taratura principale si esegue nella GUI SRC. Non applicare compensazioni casuali di Windows per nascondere estremi sbagliati; controlla prima i valori nella scheda.')

page('Assegna gli assi nel simulatore','I nomi dei menu cambiano da gioco a gioco. Cerca Impostazioni, Comandi/Controlli e la sezione dei pedali.',[
('Assegna acceleratore, freno e frizione separatamente','Seleziona il comando acceleratore e muovi solo il gas. Ripeti per freno e frizione. Usa assi separati se il gioco offre la scelta fra separati e combinati.'),
('Completa la procedura guidata del gioco','Quando richiesto, rilascia del tutto e premi al massimo utilizzabile. Non modificare la taratura SRC solo perché il gioco deve ancora riconoscere il nuovo dispositivo.'),
('Verifica direzione e ritorno a zero','Se un pedale risulta sempre premuto nel gioco ma è corretto nella GUI e in Windows, controlla l’inversione di quell’asse nel gioco. Non invertire contemporaneamente sia GUI sia gioco senza una ragione.'),
('Parti da una risposta neutra','Riduci le correzioni duplicate: prima verifica la risposta con la curva SRC scelta e impostazioni del gioco coerenti. Salva il profilo comandi del simulatore e fai una prova in una sessione sicura.')],note=('Risultato atteso','A piede sollevato nessun comando resta attivo; gas, freno e frizione agiscono sul rispettivo indicatore. La vibrazione è una configurazione separata, nelle prossime pagine.'))

page('Prima prova del motore','Esegui questa pagina solo con hardware e alimentazione approvati come descritto a pagina 4. Tieni lontani oggetti e dita dalle parti mobili.',[
('Connetti il percorso corretto','V1: usa la stessa connessione HID. V2/V3: in IMPOSTAZIONI scegli la porta del controller motore e premi “Connetti motore”. Attendi il riconoscimento: sul Nano possono servire fino a 10 secondi.'),
('Collega l’alimentazione motore prevista','Solo dopo il controllo dell’hardware e della polarità effettuato dal costruttore. Se c’è un comportamento anomalo, scollega l’alimentazione del motore e interrompi la prova.'),
('Imposta una potenza bassa e premi TEST','Apri ABS E BLOCCAGGIO RUOTE. Nel riquadro del test manuale abbassa il cursore, ad esempio intorno al 20%, poi premi TEST · 250 ms una volta. Non occorre avviare un gioco per questa prova.'),
('Valuta il risultato','Devi sentire un breve impulso, poi l’arresto. Se non senti nulla, non alzare subito al massimo: controlla identità motore, alimentazione e pagina 31. Se il motore resta acceso, interrompi e chiedi assistenza.')],image='nano-tab-1-1920.png',crop=(378,769,1544,864),height=105,marks=[(1,580,837,40,20),(2,1450,815,-50,15)],note=('La potenza nella schermata è dimostrativa','Prima del tuo test abbassala. I pulsanti TEST provano l’uscita motore, ma non dimostrano che il gioco stia inviando ABS o bloccaggio.'))

page('ABS e bloccaggio: regola gli effetti','Due eventi diversi comandano lo stesso motore. Inizia con intensità contenute e modifica un parametro alla volta.',[
('Scegli gioco e collegamento telemetria','In alto scegli il gioco/profilo e la sorgente: Automatico, iRacing oppure SimHub. Le regolazioni degli effetti vengono ricordate per il gioco selezionato.'),
('Abilita gli effetti che vuoi usare','Spunta “Attiva vibrazione ABS” e/o “Attiva bloccaggio ruote”. Regola le rispettive intensità. Un test manuale riuscito non abilita automaticamente queste caselle.'),
('Regola la soglia del bloccaggio','La soglia indica la perdita di rotolamento necessaria all’attivazione; il valore iniziale mostrato è 20%. Se la alzi, occorre una perdita maggiore. Verifica il comportamento in pista.'),
('Controlla che le condizioni siano soddisfatte','Gli effetti richiedono telemetria recente, sessione attiva, velocità almeno 10 km/h e freno almeno 2%. Pausa, menu, replay e dati scaduti li disattivano. Se il gioco non espone l’ABS, il segnale non viene inventato.')],image='nano-tab-1-1920.png',crop=(378,433,1544,682),height=145,note=('Quando ABS e bloccaggio arrivano insieme','Il motore riceve l’effetto più forte, non la somma delle due potenze. Prima prova gli effetti separatamente per capire quale senti.'))

page('iRacing: collegamento diretto','Per il percorso diretto, la GUI legge i dati condivisi da iRacing mentre il simulatore è aperto.',[
('Apri la GUI e connetti i controller necessari','Il controller HID serve ai pedali; quello motore separato serve nelle V2/V3. Prima verifica che TEST · 250 ms funzioni.'),
('Scegli iRacing oppure Automatico','Nella pagina ABS E BLOCCAGGIO RUOTE seleziona il profilo coerente e abilita gli effetti desiderati. Con Automatico, se è presente telemetria SimHub recente, questa ha precedenza sul collegamento diretto.'),
('Entra in una sessione e guida','Non fermarti al menu o al replay. Prova in pista sopra 10 km/h, applicando il freno. Osserva lo stato telemetria nella GUI prima di cambiare intensità.'),
('Se manca il bloccaggio, valuta SimHub','Il collegamento diretto può non disporre di tutte le velocità ruota necessarie. Lo stato segnala le limitazioni; puoi provare il percorso SimHub se fornisce dati adeguati. L’assenza del segnale ABS della vettura non è un guasto del motore.')],image='nano-tab-1-1920.png',crop=(378,268,1000,415),height=130,note=('Non occorre abilitare file di registrazione per questa lettura','Il percorso diretto usa i dati condivisi del simulatore. Non modificare impostazioni di iRacing a caso: controlla prima sorgente, stato e condizioni di attivazione.'))

page('SimHub: prepara il plugin SRC','Questo percorso richiede SimHub e la GUI SRC entrambi aperti durante la guida. Il plugin invia alla GUI la telemetria necessaria agli effetti.',[
('Installa SimHub dal sito ufficiale','Apri simhubdash.com e usa la pagina Download. La versione 9.13.3 di riferimento indica Windows 11 a 64 bit come requisito minimo; su Windows 10 il funzionamento non è garantito da SimHub.'),
('Chiudi SimHub e installa il plugin','Nel setup SRC attiva l’opzione plugin e indica la cartella che contiene SimHubWPF.exe. Se hai saltato il passaggio, puoi riavviare il setup SRC e selezionare quella cartella.'),
('In alternativa usa la copia già inclusa','A SimHub chiuso, copia PedalHaptics.SimHub.dll dalla sottocartella simhub dell’app SRC nella cartella che contiene SimHubWPF.exe. Non scegliere una cartella a caso e non copiare dentro Plugins se il setup indica la cartella principale.'),
('Apri SimHub e abilita la funzione','La DLL copiata non basta: segui le due pagine successive per trovare e attivare “SRC Pedals ABS + Wheel Lock”. I nomi inglesi sono quelli dell’interfaccia SimHub.')],note=('Non serve un’applicazione a pagamento per questo tutorial','Le istruzioni non richiedono di comprare una licenza. Per installazione e requisiti aggiornati consulta sempre il sito ufficiale indicato a pagina 34.'))

start('SimHub: trova la funzione SRC','ATTIVAZIONE - PASSI 1 E 2')
text('Avvia SimHub dopo aver copiato il plugin. Le schermate di riferimento sono della versione 9.13.3; posizione e stile possono cambiare nelle versioni successive.')
shot('simhub-features.png',crop=(0,650,740,1040),height=170,marks=[(1,145,938,65,30)],caption=False,asset=True)
text('<b>1.</b> Premi <b>Add/remove features</b> nell’area inferiore sinistra di SimHub.',11)
shot('simhub-search.png',crop=(0,0,1125,260),height=155,marks=[(2,350,122,55,-25)],caption=False,asset=True)
text('<b>2.</b> Nella finestra <b>Enabled Features</b>, scrivi <b>SRC</b> nel campo <b>Search name or text</b>. Cerca il plugin chiamato SRC Pedals ABS + Wheel Lock.',11)
box('Se non compare','Chiudi SimHub completamente. Controlla che la DLL sia nella stessa cartella di SimHubWPF.exe e riapri. Se Windows segnala un blocco del file, verifica prima l’origine del pacchetto; non disattivare le protezioni del PC.')

start('SimHub: abilita e prova in pista','ATTIVAZIONE - PASSO 3')
shot('simhub-src-plugin.png',height=235,marks=[(1,1060,218,-50,25)],caption=False,asset=True)
steps([('Porta l’interruttore su attivo','Abilita “SRC Pedals ABS + Wheel Lock”: l’interruttore deve diventare verde. Premi OK e riavvia SimHub se richiesto.'),('Configura il simulatore in SimHub','Seleziona il gioco corretto e completa la configurazione richiesta da SimHub per quel gioco. Verifica che SimHub riceva dati reali: plugin attivo e gioco aperto non garantiscono da soli la presenza di telemetria.'),('Torna alla GUI SRC','Scegli SimHub o Automatico, abilita ABS/bloccaggio e lascia aperte entrambe le applicazioni. In pista percorri qualche metro senza frenare, poi prova una frenata sopra 10 km/h.'),('Se il motore non reagisce, separa i due test','Il TEST della GUI prova il motore. La guida in pista prova il percorso gioco-SimHub-GUI. I test ShakeIt di SimHub non vengono trasmessi dal plugin SRC.')])

page('Ogni giorno: accendi e guida','Dopo una prima configurazione corretta non devi riprogrammare la scheda o ricalibrare tutto a ogni sessione.',[
('Controlla cavi e connessioni','Collega le USB nella configurazione approvata per la tua PCB. Se usi la vibrazione, prepara l’alimentazione motore prevista. Controlla che i pedali siano liberi e la meccanica sia stabile.'),
('Avvia la GUI quando ti servono controllo o effetti','La calibrazione salvata resta nella scheda. I pedali HID possono funzionare senza la GUI aperta; per gli effetti gestiti dal programma la GUI deve rimanere in esecuzione. Con SimHub serve anche SimHub aperto.'),
('Verifica un rapido 0%-100% e lo stato','Controlla assi, famiglia e controller motore se previsto. Se una COM è cambiata, aggiorna l’elenco. La connessione automatica motore usa l’identità riconosciuta; una disconnessione manuale va rispettata.'),
('Decidi come gestire la chiusura','In IMPOSTAZIONI puoi scegliere avvio con Windows, avvio ridotto e riduzione nell’area vicino all’orologio. Se la X nasconde la finestra, per chiudere davvero fai clic destro sull’icona e scegli Esci.')],note=('A fine utilizzo','Attendi sempre la fine di eventuali salvataggi o caricamenti. La chiusura della GUI interrompe la gestione della vibrazione. Non cambiare i cablaggi con alimentazione presente.'))

page('Problemi USB e connessione','Sintomo: non compare la COM, CONNETTI fallisce oppure il dispositivo non viene riconosciuto.',[
('Non compare nessuna porta','Prova un cavo USB dati verificato, un’altra presa diretta e una sola scheda alla volta. Guarda Gestione dispositivi prima e dopo il collegamento. LED accesi non significano comunicazione attiva.'),
('Windows mostra un dispositivo sconosciuto','Lascia completare Windows Update. Se il controller usa FTDI, usa solo il driver VCP ufficiale FTDI o quello indicato dal costruttore per quella scheda. Non installare driver casuali e non presumere che ogni Nano usi lo stesso convertitore.'),
('La COM c’è ma risulta occupata','Chiudi altre copie della GUI, Arduino IDE, monitor seriali e programmi che aprono quella porta. Aggiorna l’elenco e seleziona di nuovo la COM identificata tramite scollegamento/ricollegamento.'),
('La GUI rileva famiglia o ruolo incompatibile','Ricontrolla PCB e presa USB, poi i firmware caricati. V2 e V3 richiedono firmware distinti anche sul controller HID. La porta giusta non rende giusto un firmware sbagliato.')],note=('Se ancora non funziona','Annota il nome mostrato in Gestione dispositivi, COM, famiglia scelta e messaggio completo della GUI. Queste informazioni rendono utile una richiesta di assistenza; “non va” da solo non identifica la causa.'))

page('Problemi di caricamento firmware','Sintomo: caricamento non avviato, mancata risposta, errore di verifica o controller assente dopo il riavvio.',[
('Il pulsante non è disponibile','Seleziona la famiglia, una porta valida e spunta la conferma della porta nel riquadro corretto. Nella V1 il riquadro di caricamento motore separato non serve.'),
('Il Leonardo non entra nel caricatore','Il programma usa il riavvio automatico a 1200 baud e cerca la porta temporanea. Non scollegare e non cambiare COM mentre sta lavorando. Se fallisce, chiudi gli altri programmi, ricontrolla cavo e porta e riprova.'),
('Il Nano non risponde al caricamento','Controlla che sia davvero la porta Nano. Se usa il vecchio bootloader, attiva la relativa casella e riprova. Questa opzione non si usa per V1 o V3 e non ripara una porta sbagliata.'),
('La scrittura o la verifica fallisce','Leggi le ultime righe del registro prima di tentare altro. Conserva una schermata dell’errore. Non considerare riuscita una scrittura senza esito positivo della verifica; se il problema si ripete, chiedi assistenza con quel registro.')],note=('Dopo un errore, riprendi in modo controllato','Aggiorna le porte ed esegui la riconnessione manuale quando richiesto. Se la memoria di avvio è danneggiata, serve una procedura specifica del costruttore: non tentare ponti o firmware di altre famiglie.'))

page('Problemi di lettura e taratura','Sintomo: un pedale non si muove, resta al 100%, cambia da solo o non conserva le impostazioni.',[
('RAW fermo o errore sensore','Verifica famiglia, sorgente freno e collegamenti a scheda spenta. In V1 gas/frizione sono A0/A1, nelle altre AIN0/AIN1. Se HX711 non risponde, una nuova curva o un profilo diverso non riparano il collegamento.'),
('RAW cambia, ma uscita sbagliata','Rifai MIN a pedale libero e MAX al massimo desiderato. Verifica Inverti, zone morte ed eventuali modifiche nel gioco. Non copiare estremi numerici da un’altra scheda.'),
('Valore instabile o corsa che arriva subito al limite','Controlla fissaggi, cablaggio sensori e alimentazione con il costruttore. Sul percorso INA333 una saturazione o un guadagno eccessivo richiedono verifica analogica; aumentare il filtro non recupera un segnale già saturo.'),
('Dopo lo spegnimento la taratura è persa','SALVA sul PC non basta: usa SALVA IN EEPROM e attendi l’esito. Verifica anche di aver ricaricato la stessa sorgente freno; INA333 e HX711 mantengono tarature separate.')],note=('In Windows va, nel gioco no?','Concentrati sulle assegnazioni del gioco: assi separati, direzione, profilo selezionato e dispositivo corretto. Non rifare il firmware per un problema limitato a un solo simulatore.'))

page('Problemi di vibrazione','Fai prima il test manuale, poi la prova del gioco: così individui in quale parte si interrompe il percorso.',[
('Il TEST della GUI non produce alcun impulso','Verifica controller e identità: V1 motore integrato; V2 Nano V2; V3 secondo Leonardo V3. Attendi fino a 10 secondi per l’identificazione del Nano. Poi verifica alimentazione motore e cablaggio con il costruttore.'),
('Il TEST funziona, ma in pista non vibra','Abilita le caselle ABS/bloccaggio, scegli gioco e sorgente coerenti e controlla lo stato telemetria. Supera 10 km/h e frena oltre il 2% in una sessione attiva. Menu, pausa e replay non sono una prova valida.'),
('Con SimHub manca il segnale','Verifica plugin attivo, gioco configurato in SimHub ed entrambe le applicazioni aperte. Non usare il test ShakeIt come verifica del plugin SRC. Se Automatico usa una sorgente indesiderata, seleziona esplicitamente SimHub o iRacing.'),
('ABS assente o bloccaggio poco convincente','La vettura o il gioco potrebbero non fornire quel segnale. Leggi lo stato e verifica separatamente gli effetti. Per il bloccaggio con SimHub percorri prima qualche metro senza frenare e poi prova, mantenendo intensità moderate.')],note=('Arresto anomalo, calore o odore','Se il motore resta acceso, il circuito scalda in modo anomalo o senti odore, interrompi la prova e scollega l’alimentazione motore. Non risolvere aumentando potenza o ripetendo impulsi.',),warn=True)

page('Backup, aggiornamenti e ripristino','Prima di aggiornare conserva una copia della configurazione e annota le versioni di entrambi i controller, se presenti.',[
('Salva un profilo leggibile nel nome','Includi famiglia, sorgente freno e data. Conserva il file in una cartella personale sottoposta a backup. Annota anche le intensità e il profilo gioco usati per la vibrazione.'),
('Conosci la cartella dei dati locali','Premi Windows + R e apri %LOCALAPPDATA%\\SRC-X1F-Unified. Qui risiedono preferenze e dati del programma; firmware-backups raccoglie i backup creati dal flusso di caricamento quando disponibili. Non è un backup completo di Windows o del bootloader.'),
('Aggiorna restando nella stessa famiglia','Chiudi i giochi e SimHub, scollega i 12 V e usa il percorso di caricamento della tua PCB. In V2/V3 aggiorna entrambi i ruoli quando il nuovo pacchetto lo richiede. Non usare le vecchie release nella cartella _OLD per tentativi casuali.'),
('Dopo l’aggiornamento ripeti le verifiche','Controlla identità, RAW, estremi, persistenza EEPROM e assi in Windows. Poi fai il breve test motore e una prova in pista. Per disinstallare chiudi prima GUI e SimHub e usa le App installate di Windows.')],note=('Ripristinare non significa ignorare una modifica hardware','Se cambi cella, sensore, amplificazione o sorgente, verifica e ricalibra anche caricando un vecchio profilo. La stessa famiglia non garantisce gli stessi estremi RAW.'))

start('Controllo finale e richiesta di aiuto','UNA PAGINA DA TENERE A PORTATA DI MANO')
text('Prima di guidare, devi poter rispondere “sì” a ciascuna delle verifiche pertinenti. Se una verifica non passa, torna alla pagina indicata.')
for t in ['La PCB è identificata e la sua alimentazione è stata approvata (4-5).','Il firmware HID corrisponde alla famiglia; il motore pure, se separato (8-11).','Ogni RAW varia premendo soltanto il suo pedale (12-13).','Riposo vicino a 0%, pieno a 100%, movimento progressivo (14-17).','Taratura salvata in EEPROM e verificata dopo riaccensione (18).','Assi corretti in Windows e nel simulatore (19-20).','Test motore breve riuscito e arresto regolare, se usato (21).','Telemetria e caselle effetti corrette per il gioco, se usate (22-26).']:
    text('[  ]  '+t,11)
box('Cosa inviare all’assistenza','Famiglia PCB; versione GUI; identità firmware HID e motore; COM di ciascun ruolo; Windows usato; sorgente freno; gioco e sorgente telemetria; testo completo dell’errore; risultato del test manuale; schermata della pagina coinvolta. Non inviare password o dati personali inutili.')
text('<b>Descrivi un tentativo preciso:</b> “Con V2, HID V2-1.0 e Nano V2-1.0, il test da 250 ms funziona; in pista su [gioco], sorgente SimHub, lo stato dice [messaggio].” È molto più utile di “la vibrazione non funziona”.',11)

start('Riferimenti e limiti della guida','DOCUMENTAZIONE DI RIFERIMENTO')
text('Questa edizione descrive GUI 4.1.0 e firmware V1-1.0, V2-1.0, V3-1.0 del progetto unificato, alla data del 26 ottobre 2026. Le etichette dei programmi esterni possono cambiare.')
text('<b>Materiale del progetto consultato</b><br/>README e identificazione firmware; controlli e procedure presenti nei sorgenti della GUI; guida SimHub inclusa nell’installer; analisi dei tre file PCB e chiarimenti sulla configurazione fisica dei jumper. Il vecchio schematico della grigia non è il riferimento: vale il PCB corretto, con gas A0, frizione A1 e motore D10.',11)
text('<b>Verifica software e verifica fisica</b><br/>Il progetto dispone di controlli software e schermate generate in modalità offline. Le schermate di questo manuale non sono prove di un dispositivo collegato: eventuali COM, stati e valori sono dimostrativi. Non sono stati caricati firmware su schede reali per realizzare il documento. I punti elettrici aperti richiedono un collaudo sull’esemplare.',11)
text('<b>Risorse ufficiali cliccabili</b>',13,True,BLUE)
for title,url,desc in [
('SimHub - download e requisiti','https://www.simhubdash.com/download-2/','Versione di riferimento 9.13.3; requisiti e distribuzione ufficiale.'),
('SimHub - documentazione','https://github.com/SHWotever/SimHub/wiki','Configurazione dei giochi e risoluzione dei problemi SimHub.'),
('FTDI - driver ufficiali','https://ftdichip.com/drivers/','Per porte seriali virtuali FTDI usa il percorso VCP, se previsto per la tua scheda.'),
('Arduino - scheda non rilevata','https://support.arduino.cc/hc/en-us/articles/4412955149586','Controlli su cavo dati, collegamento USB e rilevamento della scheda.')]:
    text(f'<link href="{url}" color="{BLUE}"><u>{title}</u></link><br/>{desc}',10.5)
box('Conserva il manuale con il pacchetto corretto','Se una release futura modifica pulsanti o procedure, usa la guida corrispondente. Per collegamenti fisici, orientamento connettori e alimentazioni fa sempre fede la documentazione validata della specifica PCB.')
c.save()
(ROOT/'tmp/pdfs/indice.json').write_text(json.dumps(titles,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'{OUT}\nPagine: {page_no}')


