using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

partial class Fluxo {
 int bossWins;
 bool reward;
 double introEnd=-1,roundStart;
 bool Boss{get{return mode==0&&level%10==0;}}
 int Chapter{get{return (level-1)/10+1;}}
 bool Intro{get{return !menu&&(lesson!=0||Boss&&Now<introEnd);}}
 static readonly int[] Milestones={2,10,20,100,200};
 int Unlocked{get{return Array.FindAll(Milestones,n=>bossWins>=n).Length;}}
 int Tier{get{return level==Total?4:level%1000==0?3:level%100==0?2:level%50==0?1:0;}}
 string BossTitle{get{return T("boss"+Tier);}}
 Color BossColor{get{return Tier==0?Danger:Tier==1?(light?Color.DarkViolet:Color.FromArgb(201,158,255)):Tier==3?mint:light?Color.FromArgb(161,88,0):Color.FromArgb(255,204,91);}}
 void BeginRound(){
 lesson=mode==0?Board.Lesson(level):0;
 reward=false;active=0;sampledAt=Now;born=Now;introEnd=born+(Boss?1.2:0);roundStart=introEnd;
 if(Boss&&lesson==0){Sound(8);Wake(1.28);}
 }
 void Crown(float x,float y,float r,Color color){
 using(var b=new SolidBrush(color)){
 g.FillPolygon(b,new[]{new PointF(x-r,y-r*.54f),new PointF(x-r*.4f,y-r*.14f),new PointF(x,y-r*.86f),new PointF(x+r*.4f,y-r*.14f),new PointF(x+r,y-r*.54f),new PointF(x+r*.73f,y+r*.43f),new PointF(x-r*.73f,y+r*.43f)});
 g.FillRectangle(b,x-r*.72f,y+r*.55f,r*1.44f,r*.19f);}
 }
 void ChapterPanel(int x,int y){
 int left=x-329,step=(level-1)%10;Color accent=Boss?BossColor:mint;
 Label(T("chapter",Chapter)+"   /   200",left,y-100,14,accent,false,true,211);
 Label(step+" / 10",left+266,y-100,13,muted,true);
 for(int i=0;i<9;i++){
 Box(left+i*30,y-78,23,6,i<step?mint:i==step?ink:subtle,3);}
 Crown(left+286,y-77,11,Boss?BossColor:orange);
 Label(T("level",level),left,y-39,30,headline,false,true,Boss?160:300);
 if(Boss)Label(BossTitle,left+232,y-39,15,accent,true,true,138);
 Label(Dimensions(board.w,board.h)+"  •  "+T("summary",board.a.Count,board.a.Count(q=>q.special||q.power!=0)),left,y-4,15,ink,false,true,310);
 Label(T("limit",budget),left,y+28,17,headline);
 Crown(left+9,y+63,9,orange);
 Label(T("defeated",bossWins),left+28,y+63,14,muted,false,true,277);
 }
 void BossIntro(double now){
 double t=Math.Min(1,Math.Max(0,(now-born)/1.2));
 double a=Math.Min(1,Math.Min(t*7,(1-t)*4));
 int x=W/2,y=H/2;
 Box(0,0,W,H,Color.FromArgb((int)(234*a),BackColor),0);
 int edge=(int)((W+260)*Math.Max(0,(t-.64)/.36))-260;
 if(t>.64){
 using(var wave=new LinearGradientBrush(new Rectangle(edge,84,260,H-128),Color.FromArgb((int)(54*a),BossColor),Color.Transparent,0f))
 g.FillRectangle(wave,edge,84,260,H-128);}
 int alpha=(int)(255*a);var tint=Color.FromArgb(alpha,BossColor);
 Crown(x,y-86,(float)(23+5*a),tint);
 Label(T("chapter",Chapter),x,y-38,17,tint,true);
 Label(BossTitle,x,y+7,40,Color.FromArgb(alpha,headline),true,true,600);
 Label(T("level",level)+"   •   "+T("summary",board.a.Count,board.a.Count(q=>q.special||q.power!=0)),x,y+60,16,Color.FromArgb(alpha,ink),true);
 Box(x-107,y+94,(int)(214*t),3,tint,1);
 }
 void BossVictory(){
 int x=W/2,y=H/2;
 Box(x-282,y-205,564,345,BossColor,26);Box(x-281,y-204,562,343,paper,25);
 Crown(x,y-169,19,BossColor);
 Label(level==Total?T("finished"):T("chapterDone",Chapter),x,y-124,26,headline,true,true,518);
 int stars=errors==0?3:errors<3?2:1;
 for(int i=0;i<3;i++)Label("★",x+36*(i-1),y-86,28,i<stars?BossColor:subtle,true);
 int sec=(int)active;
 Label((sec/60).ToString("00")+":"+(sec%60).ToString("00")+"   •   "+T("arrows")+" "+removed,x,y-48,17,ink,true);
 Label(T("score",moves,errors,roundBest),x,y-17,15,muted,true,true,518);
 Label(reward?T("earned",10+Unlocked)+"  •  "+GemName(9+Unlocked):T("defeated",bossWins),x,y+12,14,BossColor,true,true,512);
 Button(FreshBox,T("exit"),false);Button(ContinueBox,replay?T("atlas"):level==Total?T("cycle"):T("chapterNext")+Forward,true);
 }
 int page,language,style;
 static readonly string[] Names={"Português","English","简体中文","हिन्दी","Español","العربية","Français","বাংলা","Bahasa Indonesia","اردو"};
 static readonly string[] Locales={"pt-BR","en-US","zh-CN","hi-IN","es-ES","ar-SA","fr-FR","bn-IN","id-ID","ur-PK"};
 static readonly Dictionary<string,string[]> Words=new Dictionary<string,string[]>{
 {"ruby",new[]{"Rubi","Ruby","红宝石","माणिक","Rubí","ياقوت","Rubis","চুনি","Rubi","یاقوت"}},
 {"emerald",new[]{"Esmeralda","Emerald","祖母绿","पन्ना","Esmeralda","زمرد","Émeraude","পান্না","Zamrud","زمرد"}},
 {"gold",new[]{"Dourada","Golden","黄金","सुनहरा","Dorada","ذهبي","Dorée","সোনালি","Emas","سنہری"}},
 {"diamond",new[]{"Diamante","Diamond","钻石","हीरा","Diamante","ألماس","Diamant","হীরা","Berlian","ہیرا"}},
 {"legend",new[]{"Lendária","Legendary","传奇","दिग्गज","Legendaria","أسطوري","Légendaire","কিংবদন্তি","Legendaris","افسانوی"}},
 {"quitTitle",new[]{"Voltar ao menu principal?","Return to the main menu?","返回主菜单？","मुख्य मेन्यू पर लौटें?","¿Volver al menú principal?","العودة إلى القائمة الرئيسية؟","Revenir au menu principal ?","মূল মেনুতে ফিরবেন?","Kembali ke menu utama?","مرکزی مینو پر واپس جائیں؟"}},
 {"quitDetail",new[]{"Ao voltar, você começará do zero.","You will start over when you return.","返回时将从头开始。","वापस आने पर फिर से शुरू करना होगा।","Al volver, empezarás de cero.","ستبدأ من جديد عند العودة.","Vous recommencerez à zéro au retour.","ফিরলে শুরু থেকে খেলতে হবে।","Saat kembali, Anda akan mulai dari awal.","واپسی پر شروع سے کھیلنا ہوگا۔"}},
 {"quitSaved",new[]{"Ao voltar, você retomará do checkpoint de 50%.","You’ll resume at the 50% checkpoint.","返回时将从半程存档点继续。","आप 50% चेकपॉइंट से फिर खेलेंगे।","Volverás al punto de control del 50 %.","ستستأنف من نقطة حفظ المنتصف.","Vous reprendrez au point de contrôle de 50 %.","ফিরলে ৫০% চেকপয়েন্ট থেকে শুরু হবে।","Anda akan melanjutkan dari titik simpan 50%.","واپسی پر آپ 50% چیک پوائنٹ سے کھیلیں گے۔"}},
 {"keepPlaying",new[]{"Continuar jogando","Keep playing","继续游戏","खेल जारी रखें","Seguir jugando","متابعة اللعب","Continuer à jouer","খেলা চালিয়ে যান","Lanjut bermain","کھیل جاری رکھیں"}},
 {"atlas",new[]{"Mapa","Map","地图","नक्शा","Mapa","الخريطة","Carte","মানচিত্র","Peta","نقشہ"}},
 {"playerName",new[]{"Nome do jogador","Player name","玩家名称","खिलाड़ी का नाम","Nombre del jugador","اسم اللاعب","Nom du joueur","খেলোয়াড়ের নাম","Nama pemain","کھلاڑی کا نام"}},
 {"welcomePlayer",new[]{"Como quer ser chamado?","What should we call you?","怎么称呼你？","हम आपको क्या बुलाएँ?","¿Cómo quieres que te llamemos?","بمَ نناديك؟","Comment vous appeler ?","আপনাকে কী নামে ডাকব?","Kami harus memanggilmu apa?","آپ کو کیا کہہ کر پکاریں؟"}},
 {"renamePlayer",new[]{"Alterar nome","Change name","更改名称","नाम बदलें","Cambiar nombre","تغيير الاسم","Changer de nom","নাম পরিবর্তন করুন","Ubah nama","نام بدلیں"}},
 {"saveName",new[]{"Salvar nome","Save name","保存名称","नाम सहेजें","Guardar nombre","حفظ الاسم","Enregistrer le nom","নাম সংরক্ষণ করুন","Simpan nama","نام محفوظ کریں"}},
 {"backup",new[]{"Backup","Backup","备份","बैकअप","Respaldo","نسخ احتياطي","Sauvegarde","ব্যাকআপ","Cadangan","بیک اپ"}},
 {"exportSave",new[]{"Salvar backup na Área de Trabalho","Save backup to desktop","将备份保存到桌面","डेस्कटॉप पर बैकअप बनाएँ","Guardar copia en el escritorio","حفظ نسخة على سطح المكتب","Enregistrer sur le bureau","ডেস্কটপে ব্যাকআপ রাখুন","Simpan cadangan di desktop","ڈیسک ٹاپ پر بیک اپ محفوظ کریں"}},
 {"importSave",new[]{"Restaurar backup","Restore backup","恢复备份","बैकअप बहाल करें","Restaurar copia","استعادة نسخة احتياطية","Restaurer une sauvegarde","ব্যাকআপ ফিরিয়ে আনুন","Pulihkan cadangan","بیک اپ بحال کریں"}},
 {"portable",new[]{"Leve seu perfil e suas partidas para outro computador.","Transfer your profile and games to another computer.","将个人资料和游戏进度转移到其他电脑。","अपनी प्रोफ़ाइल और गेम दूसरे कंप्यूटर पर ले जाएँ।","Lleva tu perfil y partidas a otro equipo.","انقل ملفك وألعابك إلى حاسوب آخر.","Transférez votre profil et vos parties vers un autre ordinateur.","প্রোফাইল ও গেম অন্য কম্পিউটারে নিন।","Pindahkan profil dan permainan ke komputer lain.","اپنا پروفائل اور کھیل دوسرے کمپیوٹر پر منتقل کریں۔"}},
 {"replaceSave",new[]{"Substituir o progresso atual? Uma cópia será salva na Área de Trabalho.","Replace current progress? A copy will be saved to your desktop.","替换当前进度？现有进度将备份到桌面。","मौजूदा प्रगति बदलें? एक कॉपी डेस्कटॉप पर सहेजी जाएगी।","¿Sustituir el progreso actual? Se guardará una copia en el escritorio.","استبدال التقدم الحالي؟ سنحفظ نسخة على سطح المكتب.","Remplacer la progression actuelle ? Une copie sera créée sur le bureau.","বর্তমান অগ্রগতি বদলাবেন? ডেস্কটপে একটি কপি রাখা হবে।","Ganti progres saat ini? Salinan akan disimpan di desktop.","موجودہ پیش رفت بدلیں؟ ایک نقل ڈیسک ٹاپ پر محفوظ ہو گی۔"}},
 {"badBackup",new[]{"Não foi possível restaurar o backup. Confira o arquivo e as permissões.","Could not restore the backup. Check the file and permissions.","无法恢复备份，请检查文件及权限。","बैकअप बहाल नहीं हुआ। फ़ाइल और अनुमतियाँ जाँचें।","No se pudo restaurar. Revisa el archivo y los permisos.","تعذرت الاستعادة. تحقق من الملف والأذونات.","Restauration impossible. Vérifiez le fichier et les autorisations.","ব্যাকআপ ফেরানো যায়নি। ফাইল ও অনুমতি দেখুন।","Gagal memulihkan. Periksa berkas dan izin.","بحالی ناکام۔ فائل اور اجازتیں چیک کریں۔"}},
 {"savedCopy",new[]{"Backup salvo","Backup saved","备份已保存","बैकअप सहेजा गया","Copia guardada","تم حفظ النسخة","Sauvegarde créée","ব্যাকআপ রাখা হয়েছে","Cadangan disimpan","بیک اپ محفوظ ہو گیا"}},
 {"profile",new[]{"Perfil","Profile","个人资料","प्रोफ़ाइल","Perfil","الملف الشخصي","Profil","প্রোফাইল","Profil","پروفائل"}},
 {"continue",new[]{"Continuar","Continue","继续","जारी रखें","Continuar","متابعة","Continuer","চালিয়ে যান","Lanjutkan","جاری رکھیں"}},
 {"auto",new[]{"Sua partida será salva para continuar de onde parou.","Your game will be saved so you can pick up where you left off.","将保存当前进度，方便下次继续。","आपकी प्रगति सहेजी जाएगी।","Se guardará la partida para continuar donde la dejaste.","ستُحفظ اللعبة لتتابع من حيث توقفت.","La partie sera enregistrée pour reprendre ici.","আপনার বর্তমান খেলা সংরক্ষিত হবে।","Permainan disimpan agar bisa dilanjutkan dari sini.","کھیل یہیں سے جاری رکھنے کے لیے محفوظ ہو جائے گا۔"}},
 {"record",new[]{"Recorde","Best time","最佳时间","सर्वश्रेष्ठ समय","Récord","أفضل وقت","Record","সেরা সময়","Waktu terbaik","بہترین وقت"}},
 {"rating",new[]{"Dificuldade","Difficulty","难度","कठिनाई","Dificultad","الصعوبة","Difficulté","কঠিনতা","Kesulitan","مشکل"}},
 {"locked",new[]{"Bloqueada","Locked","未解锁","बंद","Bloqueado","مغلق","Verrouillé","লক করা","Terkunci","مقفل"}},
 {"current",new[]{"Em curso","Current","当前关卡","वर्तमान","Actual","الحالية","En cours","বর্তমান","Saat ini","موجودہ"}},
 {"plans",new[]{"Simulações ganhas","Simulated wins","模拟胜局","सिमुलेशन जीत","Simulaciones ganadas","محاكاة ناجحة","Simulations gagnées","সিমুলেশনে জয়","Simulasi menang","کامیاب آزمائشیں"}},
 {"decisions",new[]{"Escolhas distintas","Unequal choices","不同选择","अलग विकल्प","Opciones distintas","خيارات متفاوتة","Choix différents","ভিন্ন বিকল্প","Pilihan berbeda","مختلف انتخاب"}},
 {"ties",new[]{"Empates locais","Local ties","局部平局","बराबर विकल्प","Empates locales","تعادل محلي","Égalités locales","সমান বিকল্প","Hasil setara","برابر انتخاب"}},
 {"estimate",new[]{"A dificuldade combina bloqueios, escolhas e 32 simulações.","Difficulty uses blockers, choices and 32 simulations.","难度取决于阻挡、选择和32次模拟。","कठिनाई में बाधाएँ, विकल्प और 32 सिमुलेशन शामिल हैं।","La dificultad combina bloqueos, opciones y 32 simulaciones.","الصعوبة حسب العوائق والخيارات و32 محاكاة.","Difficulté selon les obstacles, les choix et 32 simulations.","বাধা, বিকল্প ও ৩২টি সিমুলেশন থেকে কঠিনতা নির্ধারিত।","Kesulitan dari rintangan, pilihan, dan 32 simulasi.","مشکل رکاوٹوں، انتخاب اور 32 آزمائشوں پر مبنی ہے۔"}},
 {"replay",new[]{"Jogar novamente","Replay","重玩","फिर खेलें","Volver a jugar","إعادة اللعب","Rejouer","আবার খেলুন","Main lagi","دوبارہ کھیلیں"}},
 {"resetNote",new[]{"Começar do zero apaga a tentativa e o checkpoint desta fase.","Starting over clears this attempt and its checkpoint.","重新开始将清除本次进度和存档点。","दोबारा शुरू करने पर यह प्रयास और चेकपॉइंट मिट जाएँगे।","Reiniciar borra el intento y el punto de control.","البدء من جديد يحذف المحاولة ونقطة الحفظ.","Recommencer efface la tentative et le point de reprise.","আবার শুরু করলে প্রচেষ্টা ও চেকপয়েন্ট মুছে যাবে।","Mulai ulang menghapus percobaan dan titik simpan.","دوبارہ شروع کرنے سے کوشش اور چیک پوائنٹ مٹ جائیں گے۔"}},
 {"time",new[]{"Tempo ativo","Active time","游玩时间","सक्रिय समय","Tiempo activo","وقت اللعب","Temps de jeu","খেলার সময়","Waktu aktif","فعال وقت"}},
 {"average",new[]{"Tempo por vitória","Time per win","平均通关时间","प्रति जीत समय","Tiempo por victoria","الوقت لكل فوز","Temps par victoire","প্রতি জয়ে সময়","Waktu per menang","فی جیت وقت"}},
 {"accuracy",new[]{"Precisão","Accuracy","准确率","सटीकता","Precisión","الدقة","Précision","নির্ভুলতা","Akurasi","درستگی"}},
 {"speed",new[]{"Acertos por minuto","Hits per minute","每分钟成功次数","सही चालें प्रति मिनट","Aciertos por minuto","الإصابات في الدقيقة","Réussites par minute","প্রতি মিনিটে সঠিক চাল","Berhasil per menit","فی منٹ درست چالیں"}},
 {"streak",new[]{"Melhor sequência","Best streak","最佳连胜纪录","सर्वश्रेष्ठ सिलसिला","Mejor racha","أفضل سلسلة","Meilleure série","সেরা ধারাবাহিকতা","Rekor beruntun","بہترین سلسلہ"}},
 {"cleared",new[]{"Setas removidas","Arrows removed","已消除的箭","हटाए गए तीर","Flechas retiradas","الأسهم المزالة","Flèches retirées","সরানো তীর","Panah dihapus","ہٹائے گئے تیر"}},
 {"efficiency",new[]{"Potencial das laranjas","Orange efficiency","橙箭利用率","नारंगी दक्षता","Rendimiento naranja","كفاءة البرتقالي","Efficacité orange","কমলা তীরের দক্ষতা","Efisiensi oranye","نارنجی تیر کی کارکردگی"}},
 {"forecast",new[]{"Tempo até o fim","Time left estimate","预计剩余时间","अनुमानित शेष समय","Tiempo estimado","الوقت المتبقي المقدر","Temps restant estimé","আনুমানিক বাকি সময়","Perkiraan sisa waktu","باقی وقت کا تخمینہ"}},
 {"week",new[]{"Últimos 7 dias","Last 7 days","最近7天","पिछले 7 दिन","Últimos 7 días","آخر 7 أيام","7 derniers jours","শেষ ৭ দিন","7 hari terakhir","گزشتہ 7 دن"}},
 {"previous",new[]{"7 dias anteriores","Previous 7 days","此前7天","उससे पहले के 7 दिन","7 días anteriores","الأيام السبعة السابقة","7 jours précédents","আগের ৭ দিন","7 hari sebelumnya","پچھلے 7 دن"}},
 {"since",new[]{"Dados locais desde a versão 3.0 • A previsão usa seu ritmo na campanha.","Local data since 3.0 • Estimate based on your campaign pace.","自3.0版起的本地数据 • 根据闯关速度估算。","3.0 से स्थानीय आँकड़े • अभियान की गति पर आधारित अनुमान।","Datos locales desde 3.0 • Estimación según tu ritmo de campaña.","بيانات محلية منذ 3.0 • التقدير حسب سرعتك في الحملة.","Données locales depuis la 3.0 • Estimation selon votre rythme en campagne.","৩.০ থেকে স্থানীয় তথ্য • অভিযানের গতি অনুযায়ী অনুমান।","Data lokal sejak 3.0 • Perkiraan berdasarkan laju kampanye.","3.0 سے مقامی اعداد و شمار • مہم کی رفتار پر مبنی تخمینہ۔"}},
 {"awards",new[]{"Conquistas","Achievements","成就","उपलब्धियाँ","Logros","الإنجازات","Succès","অর্জন","Pencapaian","کامیابیاں"}},
 {"collection",new[]{"Flechas especiais de coleção","Collectible arrow styles","收藏箭头","संग्रह के तीर","Flechas de colección","مجموعة الأسهم","Flèches de collection","সংগ্রহের তীর","Koleksi panah","تیروں کا مجموعہ"}},
 {"chapters",new[]{"Capítulos completos","Chapters cleared","已完成章节","पूरे अध्याय","Capítulos terminados","الفصول المكتملة","Chapitres terminés","সম্পূর্ণ অধ্যায়","Bab selesai","مکمل ابواب"}},
 {"settings",new[]{"Configurações","Settings","设置","सेटिंग","Ajustes","الإعدادات","Paramètres","সেটিংস","Pengaturan","ترتیبات"}},
 {"general",new[]{"Geral","General","常规","सामान्य","General","عام","Général","সাধারণ","Umum","عمومی"}},
 {"style",new[]{"Flechas","Arrows","箭头","तीर","Flechas","الأسهم","Flèches","তীর","Panah","تیر"}},
 {"language",new[]{"Idioma","Language","语言","भाषा","Idioma","اللغة","Langue","ভাষা","Bahasa","زبان"}},
 {"theme",new[]{"Tema do jogo","Game theme","游戏主题","गेम की थीम","Tema del juego","مظهر اللعبة","Thème du jeu","গেমের থিম","Tema permainan","گیم کا تھیم"}},
 {"light",new[]{"Claro","Light","浅色","हल्का","Claro","فاتح","Clair","হালকা","Terang","روشن"}},
 {"dark",new[]{"Escuro","Dark","深色","गहरा","Oscuro","داكن","Sombre","গাঢ়","Gelap","تاریک"}},
 {"volume",new[]{"Volume dos efeitos","Sound effects volume","音效音量","ध्वनि प्रभावों की आवाज़","Volumen de efectos","مستوى صوت المؤثرات","Volume des effets","শব্দের মাত্রা","Volume efek suara","صوتی اثرات کی آواز"}},
 {"mute",new[]{"Silenciar","Mute","静音","आवाज़ बंद करें","Silenciar","كتم الصوت","Couper le son","শব্দ বন্ধ করুন","Bisukan","آواز بند کریں"}},
 {"back",new[]{"Voltar","Back","返回","वापस","Volver","رجوع","Retour","ফিরুন","Kembali","واپس"}},
 {"free",new[]{"Modo livre","Free play","自由模式","मुक्त खेल","Modo libre","اللعب الحر","Jeu libre","মুক্ত খেলা","Mode bebas","آزاد کھیل"}},
 {"campaign",new[]{"Campanha","Campaign","闯关模式","अभियान","Campaña","الحملة","Campagne","অভিযান","Kampanye","مہم"}},
 {"start",new[]{"Iniciar campanha","Start campaign","开始闯关","अभियान शुरू करें","Iniciar campaña","بدء الحملة","Jouer la campagne","অভিযান শুরু করুন","Mulai kampanye","مہم شروع کریں"}},
 {"easy",new[]{"Fácil","Easy","简单","आसान","Fácil","سهل","Facile","সহজ","Mudah","آسان"}},
 {"medium",new[]{"Médio","Medium","普通","मध्यम","Medio","متوسط","Moyen","মাঝারি","Sedang","درمیانہ"}},
 {"hard",new[]{"Difícil","Hard","困难","कठिन","Difícil","صعب","Difficile","কঠিন","Sulit","مشکل"}},
 {"random",new[]{"1.500 mapas por dificuldade • Sorteio a cada partida","1,500 maps per difficulty • Random draw each game","每种难度 1,500 张地图，每局随机抽取","हर कठिनाई में 1,500 नक्शे • हर बार यादृच्छिक चयन","1500 mapas por dificultad • Selección al azar","1500 خريطة لكل صعوبة • اختيار عشوائي لكل لعبة","1 500 grilles par difficulté • Tirage à chaque partie","প্রতি স্তরে ১,৫০০টি ছক • প্রতি খেলায় এলোমেলো বাছাই","1.500 peta per tingkat • Dipilih acak tiap permainan","ہر درجے میں 1,500 نقشے • ہر بار اتفاقی انتخاب"}},
 {"easyInfo",new[]{"Sem bônus obrigatório","No bonus required","无需奖励","बोनस ज़रूरी नहीं","Sin bonificación obligatoria","لا يلزم الحصول على مكافآت","Aucun bonus requis","বোনাস লাগবে না","Tanpa syarat bonus","بونس ضروری نہیں"}},
 {"mediumInfo",new[]{"Ritmo da campanha","Campaign difficulty","难度与闯关模式相当","अभियान जैसी कठिनाई","Como en la campaña","بصعوبة الحملة","Comme en campagne","অভিযানের মতো","Setara kampanye","مہم جیسی مشکل"}},
 {"chapter",new[]{"Capítulo {0}","Chapter {0}","第 {0} 章","अध्याय {0}","Capítulo {0}","الفصل {0}","Chapitre {0}","অধ্যায় {0}","Bab {0}","باب {0}"}},
 {"chapterDone",new[]{"Capítulo {0} concluído!","Chapter {0} complete!","第 {0} 章已完成！","अध्याय {0} पूरा हुआ!","¡Capítulo {0} completado!","اكتمل الفصل {0}!","Chapitre {0} terminé !","অধ্যায় {0} সম্পূর্ণ!","Bab {0} selesai!","باب {0} مکمل!"}},
 {"chapterNext",new[]{"Próximo capítulo","Next chapter","下一章","अगला अध्याय","Capítulo siguiente","الفصل التالي","Chapitre suivant","পরবর্তী অধ্যায়","Bab berikutnya","اگلا باب"}},
 {"defeated",new[]{"Chefões vencidos: {0}","Bosses defeated: {0}","已击败首领 {0}","हराए गए बॉस: {0}","Jefes vencidos: {0}","الزعماء المهزومون {0}","Boss vaincus : {0}","পরাজিত বস: {0}","Bos dikalahkan: {0}","شکست خوردہ باس: {0}"}},
 {"earned",new[]{"Flecha {0} desbloqueada!","Arrow {0} unlocked!","已解锁箭头 {0}！","तीर {0} खुल गया!","¡Flecha {0} desbloqueada!","فُتح السهم {0}!","Flèche {0} débloquée !","তীর {0} খুলেছে!","Panah {0} terbuka!","تیر {0} کھل گیا!"}},
 {"boss0",new[]{"Chefão","Boss","首领","बॉस","Jefe","الزعيم","Boss","বস","Bos","باس"}},
 {"boss1",new[]{"Chefe Elite","Elite boss","精英首领","एलीट बॉस","Jefe de élite","زعيم النخبة","Boss élite","এলিট বস","Bos elite","اعلیٰ باس"}},
 {"boss2",new[]{"Grande Mestre","Grandmaster","大师","महागुरु","Gran maestro","المعلم الأكبر","Grand maître","মহাগুরু","Mahaguru","استادِ اعظم"}},
 {"boss3",new[]{"Lendário","Legendary","传奇首领","दिग्गज","Legendario","الأسطوري","Légendaire","কিংবদন্তি","Legendaris","افسانوی"}},
 {"boss4",new[]{"Chefe final","Final boss","最终首领","अंतिम बॉस","Jefe final","الزعيم الأخير","Boss final","চূড়ান্ত বস","Bos terakhir","آخری باس"}},
 {"hardInfo",new[]{"150 a 198 camadas","150–198 layers","150 至 198 层","150–198 परतें","150–198 capas","150–198 طبقة","150 à 198 couches","১৫০–১৯৮ স্তর","150–198 lapisan","150–198 تہیں"}},
 {"levels",new[]{"2.000 fases","2,000 levels","2,000 关","2,000 स्तर","2 000 niveles","2000 مرحلة","2 000 niveaux","২,০০০ ধাপ","2.000 level","2,000 درجے"}},
 {"level",new[]{"Fase {0}","Level {0}","第 {0} 关","स्तर {0}","Nivel {0}","المرحلة {0}","Niveau {0}","ধাপ {0}","Level {0}","درجہ {0}"}},
 {"summary",new[]{"{0} setas • Especiais: {1}","{0} arrows • Special: {1}","{0} 支箭 • 特殊箭 {1} 支","{0} तीर • विशेष: {1}","{0} flechas • Especiales: {1}","الأسهم {0} • الخاصة {1}","{0} flèches • Spéciales : {1}","{0}টি তীর • বিশেষ: {1}","{0} panah • Spesial: {1}","{0} تیر • خاص: {1}"}},
 {"limit",new[]{"Limite de {0} jogadas","Move limit: {0}","最多 {0} 步","चालों की सीमा: {0}","Límite de {0} jugadas","حد الحركات {0}","Limite de coups : {0}","চালের সীমা: {0}","Batas langkah: {0}","چالوں کی حد: {0}"}},
 {"orange",new[]{"Lança até 6 brancas próximas com saída livre","Launch up to 6 nearby unblocked white arrows","发射最多6支附近未被挡住的白箭","पास के 6 तक सफेद तीर छोड़ें जिनका रास्ता साफ़ है","Lanza hasta 6 blancas cercanas con salida libre","تطلق حتى ٦ أسهم بيضاء قريبة مسارها مفتوح","Lance jusqu’à 6 flèches blanches proches et libres","কাছের সর্বোচ্চ ৬টি বাধাহীন সাদা তীর ছোড়ে","Luncurkan hingga 6 panah putih terdekat tanpa penghalang","قریب کے ۶ تک سفید تیر چلائیں جن کا راستہ صاف ہو"}},
 {"map",new[]{"Neste mapa","This map","当前地图","इस नक्शे पर","Este mapa","هذه الخريطة","Cette grille","এই ছক","Peta ini","یہ نقشہ"}},
 {"turns",new[]{"curvas","bends","转弯","मोड़","curvas","منعطفات","virages","বাঁক","belokan","موڑ"}},
 {"layers",new[]{"camadas","layers","层数","परतें","capas","طبقات","couches","স্তর","lapisan","تہیں"}},
 {"longest",new[]{"Maior seta: {0} casas • Saídas: {1}","Longest: {0} cells • Openings: {1}","最长 {0} 格 • 出口 {1} 个","सबसे लंबा: {0} खाने • निकास: {1}","Más larga: {0} casillas • Salidas: {1}","الأطول {0} خانة • المخارج {1}","Max. : {0} cases • Sorties : {1}","দীর্ঘতম: {0} ঘর • পথ: {1}","Terpanjang: {0} petak • Jalan keluar: {1}","سب سے لمبا: {0} خانے • راستے: {1}"}},
 {"history",new[]{"Seu histórico","Your stats","个人记录","आपके आँकड़े","Tu historial","سجلك","Vos statistiques","আপনার পরিসংখ্যান","Statistik Anda","آپ کا ریکارڈ"}},
 {"wins",new[]{"vitórias","wins","获胜次数","जीत","victorias","انتصارات","victoires","জয়","kemenangan","فتوحات"}},
 {"perfect",new[]{"sem erros","flawless wins","零失误获胜","बिना गलती जीत","sin errores","بلا أخطاء","sans faute","নির্ভুল জয়","tanpa kesalahan","بغیر غلطی جیت"}},
 {"arrowsWon",new[]{"setas nas vitórias","arrows in wins","获胜时消除的箭","जीत में हटाए तीर","flechas en victorias","أسهم في الانتصارات","flèches en victoire","জয়ে সরানো তীর","panah saat menang","جیت میں ہٹائے تیر"}},
 {"combo",new[]{"maior combo","best combo","最高连击","सबसे बड़ा कॉम्बो","mejor combo","أكبر سلسلة","meilleur combo","সেরা কম্বো","kombo terbaik","بہترین کومبو"}},
 {"empty",new[]{"Sem vidas","Out of lives","生命已用完","जीवन खत्म","Sin vidas","نفدت الأرواح","Plus de vies","জীবন শেষ","Nyawa habis","جانیں ختم"}},
 {"resume",new[]{"De onde quer continuar com 6 vidas?","Where do you want to resume with 6 lives?","恢复 6 条生命后从哪里继续？","6 जीवन के साथ कहाँ से शुरू करें?","¿Desde dónde quieres seguir con 6 vidas?","من أين تريد المتابعة بست أرواح؟","Où reprendre avec 6 vies ?","৬টি জীবন নিয়ে কোথা থেকে শুরু করবেন?","Lanjut dari mana dengan 6 nyawa?","6 جانوں کے ساتھ کہاں سے شروع کریں؟"}},
 {"half",new[]{"Metade • Setas: {0} • Jogadas: {1}","Halfway • Arrows: {0} • Moves: {1}","半程存档 • 剩余箭数 {0} • 剩余步数 {1}","आधा सफ़र • तीर: {0} • चालें: {1}","Mitad • Flechas: {0} • Jugadas: {1}","منتصف المرحلة • الأسهم {0} • الحركات {1}","Mi-parcours • Flèches : {0} • Coups : {1}","অর্ধেক • তীর: {0} • চাল: {1}","Titik tengah • Panah: {0} • Langkah: {1}","نصف راستہ • تیر: {0} • چالیں: {1}"}},
 {"restart",new[]{"Começar do zero","Start over","重新开始","फिर से शुरू करें","Volver a empezar","البدء من جديد","Recommencer","আবার শুরু করুন","Mulai ulang","دوبارہ شروع کریں"}},
 {"restore",new[]{"Voltar ao checkpoint","Resume at 50%","从半程继续","50% से जारी रखें","Seguir desde el 50 %","المتابعة من المنتصف","Reprendre à 50 %","৫০% থেকে চালান","Lanjut dari 50%","50% سے جاری رکھیں"}},
 {"clear",new[]{"Mapa concluído!","Map cleared!","地图已完成！","नक्शा पूरा हुआ!","¡Mapa completado!","اكتملت الخريطة!","Grille terminée !","ছক সম্পূর্ণ!","Peta selesai!","نقشہ مکمل!"}},
 {"finished",new[]{"Campanha concluída!","Campaign complete!","全部通关！","अभियान पूरा हुआ!","¡Campaña completada!","اكتملت الحملة!","Campagne terminée !","অভিযান সম্পূর্ণ!","Kampanye selesai!","مہم مکمل!"}},
 {"complete",new[]{"Fase {0} concluída!","Level {0} complete!","第 {0} 关已完成！","स्तर {0} पूरा हुआ!","¡Nivel {0} completado!","اكتملت المرحلة {0}!","Niveau {0} terminé !","ধাপ {0} সম্পূর্ণ!","Level {0} selesai!","درجہ {0} مکمل!"}},
 {"score",new[]{"Jogadas: {0} • Erros: {1} • Maior combo: {2}","Moves: {0} • Mistakes: {1} • Best combo: {2}","步数 {0} • 失误 {1} • 最高连击 {2}","चालें: {0} • गलतियाँ: {1} • सर्वश्रेष्ठ कॉम्बो: {2}","Jugadas: {0} • Errores: {1} • Mejor combo: {2}","الحركات {0} • الأخطاء {1} • أكبر سلسلة {2}","Coups : {0} • Erreurs : {1} • Meilleur combo : {2}","চাল: {0} • ভুল: {1} • সেরা কম্বো: {2}","Langkah: {0} • Kesalahan: {1} • Kombo terbaik: {2}","چالیں: {0} • غلطیاں: {1} • بہترین کومبو: {2}"}},
 {"again",new[]{"Sortear outro mapa nesta dificuldade?","Play another random map at this difficulty?","随机选择同一难度的另一张地图？","इसी कठिनाई का कोई और नक्शा खेलें?","¿Otro mapa al azar de esta dificultad?","هل تريد خريطة عشوائية أخرى بنفس الصعوبة؟","Une autre grille au hasard du même niveau ?","একই কঠিনতায় আরেকটি ছক খেলবেন?","Acak peta lain dengan tingkat yang sama?","اسی مشکل کا کوئی اور نقشہ کھیلیں؟"}},
 {"cycle",new[]{"Novo ciclo a partir da fase 1","Start a new run at level 1","从第 1 关开启新一轮","स्तर 1 से नई शुरुआत","Nuevo ciclo desde el nivel 1","جولة جديدة من المرحلة الأولى","Nouveau cycle au niveau 1","ধাপ ১ থেকে আবার শুরু","Putaran baru dari level 1","درجہ 1 سے نیا دور"}},
 {"unlock",new[]{"Fase {0} desbloqueada","Level {0} unlocked","已解锁第 {0} 关","स्तर {0} खुल गया","Nivel {0} desbloqueado","فُتحت المرحلة {0}","Niveau {0} débloqué","ধাপ {0} খুলেছে","Level {0} terbuka","درجہ {0} کھل گیا"}},
 {"exit",new[]{"Sair","Exit","退出","बाहर जाएँ","Salir","خروج","Quitter","বের হন","Keluar","باہر جائیں"}},
 {"draw",new[]{"Sortear outro","Random map","随机换图","दूसरा नक्शा","Otro al azar","خريطة عشوائية","Autre grille","অন্য ছক","Acak lagi","نیا نقشہ"}},
 {"next",new[]{"Próximo","Next","下一关","अगला","Siguiente","التالي","Suivant","পরবর্তী","Berikutnya","اگلا"}},
 {"grid",new[]{"Grade","Grid","网格","ग्रिड","Cuadrícula","شبكة","Grille","গ্রিড","Kisi","گرڈ"}},
 {"moves",new[]{"Jogadas","Moves","剩余步数","चालें","Jugadas","الحركات","Coups","চাল","Langkah","چالیں"}},
 {"arrows",new[]{"Setas","Arrows","剩余箭数","तीर","Flechas","الأسهم","Flèches","তীর","Panah","تیر"}},
 {"open",new[]{"Caminho livre","Path clear","路径畅通","रास्ता साफ़ है","Camino libre","المسار مفتوح","Voie libre","পথ খালি","Jalur bebas","راستہ صاف ہے"}},
 {"blocked",new[]{"Bloqueio no círculo vermelho","Obstacle in the red circle","红圈内有障碍","लाल घेरे में रुकावट है","Obstáculo en el círculo rojo","العائق داخل الدائرة الحمراء","Obstacle dans le cercle rouge","লাল বৃত্তে বাধা আছে","Rintangan dalam lingkaran merah","سرخ دائرے میں رکاوٹ ہے"}},
 {"powersCount",new[]{"Flechas especiais  {0}/6","Special arrows  {0}/6","特殊箭头  {0}/6","विशेष तीर  {0}/6","Flechas especiales  {0}/6","الأسهم الخاصة  {0}/6","Flèches spéciales  {0}/6","বিশেষ তীর  {0}/6","Panah spesial  {0}/6","خاص تیر  {0}/6"}},
 {"newSkill",new[]{"Nova flecha","New arrow","新箭头","नया तीर","Nueva flecha","سهم جديد","Nouvelle flèche","নতুন তীর","Panah baru","نیا تیر"}},
 {"understood",new[]{"Entendi","Got it","知道了","समझ गया","Entendido","فهمت","Compris","বুঝেছি","Mengerti","سمجھ گیا"}},
 {"name1",new[]{"Laranja","Orange","橙色","नारंगी","Naranja","برتقالي","Orange","কমলা","Oranye","نارنجی"}},
 {"name2",new[]{"Azul","Blue","蓝色","नीला","Azul","أزرق","Bleue","নীল","Biru","نیلا"}},
 {"name3",new[]{"Verde","Green","绿色","हरा","Verde","أخضر","Verte","সবুজ","Hijau","سبز"}},
 {"name4",new[]{"Roxa","Purple","紫色","बैंगनी","Morada","بنفسجي","Violette","বেগুনি","Ungu","جامنی"}},
 {"name5",new[]{"Dourada","Gold","金色","सुनहरा","Dorada","ذهبي","Dorée","সোনালি","Emas","سنہری"}},
 {"name6",new[]{"Prateada","Silver","银色","चाँदी का","Plateada","فضي","Argentée","রুপালি","Perak","چاندی کا"}},
 {"skill1",new[]{"Lança até 6 brancas próximas com saída livre","Launch up to 6 nearby unblocked white arrows","发射最多6支附近未被挡住的白箭","पास के 6 तक सफेद तीर छोड़ें जिनका रास्ता साफ़ है","Lanza hasta 6 blancas cercanas con salida libre","تطلق حتى ٦ أسهم بيضاء قريبة مسارها مفتوح","Lance jusqu’à 6 flèches blanches proches et libres","কাছের সর্বোচ্চ ৬টি বাধাহীন সাদা তীর ছোড়ে","Luncurkan hingga 6 panah putih terdekat tanpa penghalang","قریب کے ۶ تک سفید تیر چلائیں جن کا راستہ صاف ہو"}},
 {"skill2",new[]{"Escudo • Protege um coração na próxima falha","Shield • Prevents one lost heart","护盾 • 抵消一次生命损失","कवच • एक बार जीवन खोने से बचाता है","Escudo • Evita perder un corazón","درع يحميك من خسارة قلب واحد","Bouclier • Évite la perte d’un cœur","ঢাল • একবার জীবন হারানো থেকে বাঁচায়","Perisai • Mencegah hilangnya satu nyawa","ڈھال • ایک بار جان ضائع ہونے سے بچاتی ہے"}},
 {"skill3",new[]{"Recupera 1 vida • máximo 6","Gain 1 life • max 6","恢复1条生命，最多6条","1 जीवन पाएं • अधिकतम 6","Recupera 1 vida • máximo 6","تضيف حياة واحدة بحد أقصى ٦","Rend 1 vie • maximum 6","১টি জীবন পান • সর্বোচ্চ ৬","Tambah 1 nyawa • maks 6","۱ جان پائیں • زیادہ سے زیادہ ۶"}},
 {"skill4",new[]{"Com a rota livre, escolha até 3 brancas, mesmo bloqueadas","Clear the path, then pick up to 3 whites, even blocked ones","路径畅通后可选择最多3支白箭，包括被挡住的","रास्ता खुलने पर 3 सफेद तीर चुनें, रुके हुए भी","Con la ruta libre, elige hasta 3 blancas, incluso bloqueadas","عند خلو المسار اختر حتى ٣ أسهم بيضاء ولو كانت محجوبة","Voie libre, choisissez jusqu’à 3 blanches, même bloquées","পথ খালি হলে ৩টি পর্যন্ত সাদা তীর বাছুন, আটকে থাকলেও","Saat jalur bebas, pilih hingga 3 panah putih, meski terhalang","راستہ صاف ہو تو ۳ تک سفید تیر چنیں، رکے ہوئے بھی"}},
 {"chooseWhite",new[]{"Escolha uma branca • Restam {0}","Pick a white arrow • {0} left","请选择白箭 • 剩余 {0}","सफेद तीर चुनें • शेष {0}","Elige una blanca • Quedan {0}","اختر سهمًا أبيض • المتبقي {0}","Choisissez une blanche • Reste {0}","সাদা তীর বাছুন • বাকি {0}","Pilih panah putih • Sisa {0}","سفید تیر چنیں • باقی {0}"}},
 {"skill5",new[]{"Dobra a próxima especial","Double the next power","下次技能效果翻倍","अगली शक्ति दोगुनी","Duplica el próximo poder","تضاعف القوة التالية","Double le prochain pouvoir","পরের শক্তি দ্বিগুণ","Gandakan kekuatan berikutnya","اگلی طاقت دگنی"}},
 {"skill6",new[]{"Atravessa 1 obstáculo","Pass through 1 obstacle","穿过1个障碍","1 बाधा पार करें","Atraviesa 1 obstáculo","تخترق عائقًا واحدًا","Traverse 1 obstacle","১টি বাধা পেরোন","Tembus 1 rintangan","۱ رکاوٹ پار کریں"}},
 {"help",new[]{"Clique para liberar • Segure para ver a rota","Click to release • Hold to see the path","点击释放，按住查看路径","क्लिक करके छोड़ें • रास्ते के लिए दबाए रखें","Clic para soltar • Mantén para ver la ruta","انقر للإطلاق • اضغط مطولًا لرؤية المسار","Clic pour libérer • Maintenir pour voir le trajet","ছাড়তে ক্লিক করুন • পথ দেখতে চেপে ধরুন","Klik untuk melepas • Tahan untuk melihat jalur","چھوڑنے کے لیے کلک کریں • راستے کے لیے دبائے رکھیں"}},
 {"checkpoint",new[]{"Checkpoint de 50%","50% checkpoint","半程存档点","50% चेकपॉइंट","Punto de control del 50 %","نقطة حفظ المنتصف","Point de reprise à 50 %","৫০% চেকপয়েন্ট","Titik simpan 50%","50% چیک پوائنٹ"}},
 {"livesOnly",new[]{"Ao perder as vidas","When lives run out","生命用完时可用","जीवन खत्म होने पर","Al agotar las vidas","عند نفاد الأرواح","Si vous perdez vos vies","জীবন শেষ হলে","Saat nyawa habis","جانیں ختم ہونے پر"}},
 {"menu",new[]{"Menu","Menu","菜单","मेन्यू","Menú","القائمة","Menu","মেনু","Menu","مینو"}},
 {"hold",new[]{"Segure para ver a rota","Hold to see the path","按住查看路径","रास्ते के लिए दबाए रखें","Mantén para ver la ruta","اضغط مطولًا لرؤية المسار","Maintenir pour voir le trajet","পথ দেখতে চেপে ধরুন","Tahan untuk melihat jalur","راستے کے لیے دبائے رکھیں"}},
 {"bonus",new[]{"Bônus agora","Current bonus","当前奖励","अभी का बोनस","Bono actual","المكافأة الحالية","Bonus actuel","বর্তমান বোনাস","Bonus saat ini","موجودہ بونس"}},
 {"need",new[]{"Bônus necessários","Bonus needed","所需奖励","ज़रूरी बोनस","Bonos necesarios","المكافآت المطلوبة","Bonus requis","প্রয়োজনীয় বোনাস","Bonus wajib","مطلوبہ بونس"}},
 {"error",new[]{"Erro ao salvar","Save failed","保存失败","सेव विफल","Error al guardar","فشل الحفظ","Échec de sauvegarde","সেভ হয়নি","Gagal menyimpan","محفوظ نہیں ہوا"}},
 {"out",new[]{"Jogadas esgotadas","Out of moves","步数已用完","चालें खत्म","Sin jugadas","نفدت الحركات","Plus de coups","চাল শেষ","Langkah habis","چالیں ختم"}},
 {"retry",new[]{"Recomeçando este mapa do zero","Restarting this map from scratch","正在重新开始本地图","नक्शा फिर से शुरू हो रहा है","Reiniciando el mapa desde cero","إعادة الخريطة من البداية","Reprise de la grille à zéro","ছকটি শুরু থেকে আবার চালু হচ্ছে","Mengulang peta ini dari awal","نقشہ شروع سے دوبارہ کھل رہا ہے"}},
 };
 bool RTL {get{return language==5||language==9;}}
 string Forward{get{return RTL?"   ←":"   →";}}
 string T(string key){return Words[key][language];}
 string T(string key,params object[] args){return string.Format(CultureInfo.GetCultureInfo(Locales[language]),T(key),args);}
 string Dimensions(int w,int h){return (RTL?"\u200e":"")+w+" × "+h+(RTL?"\u200e":"");}
 void TitleText(){Text="ViraFlecha   •   "+T("campaign")+"   /   "+T("free");}
 void Label(string str,float x,float y,float size,Color c,bool center=false,bool bold=true,float limit=0,int locale=-1){
 int id=locale<0?language:locale;
 bool rtl=(id==5||id==9)&&str!="ViraFlecha";
 string family=id==2?"Microsoft YaHei UI":id==3||id==7?"Nirmala UI":"Segoe UI";
 if(str=="♥"||str=="ViraFlecha"||str=="→"||str=="←")family="Segoe UI";
 using(var f=new Font(family,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(c))
 using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:rtl?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center}){
 if(rtl)fmt.FormatFlags|=StringFormatFlags.DirectionRightToLeft;
 float width=limit>0?g.MeasureString(str,f).Width:0;
 if(width>limit){
 using(var small=new Font(f.FontFamily,size*limit/width,f.Style,GraphicsUnit.Pixel))g.DrawString(str,small,b,x,y,fmt);
 }else g.DrawString(str,f,b,x,y,fmt);
 }}
 Rectangle Tab(int i){return new Rectangle(W/2-280+141*i,H/2-201,137,38);}
 Rectangle Item(int i){if(page==1)return new Rectangle(W/2-280+189*(i%3),H/2-147+57*(i/3),182,49);return new Rectangle(W/2-280+286*(i%2),H/2-147+57*(i/2),274,49);}
 bool SettingsHot(Point p){
 if(BackBox.Contains(p))return true;
 for(int i=0;i<4;i++)if(Tab(i).Contains(p))return true;
 if(page==3)return ExportBox.Contains(p)||ImportBox.Contains(p);
 if(page==0)return Slider.Contains(p)||MuteBox.Contains(p)||LightBox.Contains(p)||DarkBox.Contains(p);
 for(int i=0;i<(page==1?15:10);i++)if(Item(i).Contains(p))return true;
 return false;}
 bool TabClick(Point p){
 for(int i=0;i<4;i++)if(Tab(i).Contains(p)){page=i;Sound(3);Invalidate();return true;}
 if(page==0||BackBox.Contains(p))return false;
 if(page==3){if(ExportBox.Contains(p))ExportDialog();else if(ImportBox.Contains(p))ImportDialog(this);return true;}
 for(int i=0;i<(page==1?15:10);i++)if(Item(i).Contains(p)){
 if(page==1){if(i>=10+Unlocked)return true;style=i;ClearLayer();}else{language=i;TitleText();}
 WritePrefs();Sound(3);Invalidate();break;}
 return true;}
 void DrawTabs(int x,int y){
 for(int i=15;i>0;i-=3)Box(x-308-i,y-249-i,616+i*2,501+i*2,Color.FromArgb(9,0,10,25),26+i);
 Box(x-308,y-253,616,501,subtle,26);Box(x-307,y-252,614,499,paper,25);
 Label(T("settings"),x,y-230,23,headline,true);
 Box(x-284,y-205,568,46,BackColor,14);
 for(int i=0;i<4;i++){
 var r=Tab(i);bool on=i==page;
 if(on||r.Contains(PointToClient(MousePosition)))Box(r.X,r.Y,r.Width,r.Height,on?panel:subtle,11);
 Label(T(i==0?"general":i==1?"style":i==2?"language":"backup"),r.X+(i==2?80:69),r.Y+19,16,on?mint:ink,true,true,i==2?93:124);
 if(i==2)using(var globe=new Pen(on?mint:ink,1.35f)){
 int cx=r.X+18,cy=r.Y+19;
 g.DrawEllipse(globe,cx-9,cy-9,18,18);
 g.DrawEllipse(globe,cx-4,cy-9,8,18);
 g.DrawLine(globe,cx-9,cy,cx+9,cy);}
 }
 }
 void DrawChoices(int x,int y){
 for(int i=0;i<(page==1?15:10);i++){
 var r=Item(i);bool selected=(page==1?style:language)==i;
 bool hot=r.Contains(PointToClient(MousePosition));
 Box(r.X,r.Y,r.Width,r.Height,selected?mint:hot?ink:subtle,13);
 Box(r.X+1,r.Y+1,r.Width-2,r.Height-2,selected?panel:hot?panel:paper,12);
 int cy=r.Y+24;
 Box(r.Right-32,cy-8,16,16,selected?mint:subtle,8);
 Box(r.Right-30,cy-6,12,12,paper,6);
 if(selected)Box(r.Right-28,cy-4,8,8,mint,4);
 if(page==2)Label(Names[i],r.X+120,cy,17,selected?mint:headline,true,true,218,i);
 else{
 Label((i+1).ToString("00"),r.X+27,cy,13,selected?mint:muted,true);
 bool locked=i>=10+Unlocked;
 if(locked){Crown(r.X+109,cy,10,orange);Label(Milestones[i-10].ToString(),r.X+76,cy,15,muted,true);continue;}
 if(i>=10){Label(GemName(i),r.X+91,cy+13,11,Gem(i),true,true,100);cy-=7;}
 int saved=style;float cell=s;
 style=i;s=i>=10?21:26;
 var pts=new List<PointF>{new PointF(r.X+50,cy+8),new PointF(r.X+82,cy+8),new PointF(r.X+82,cy-7),new PointF(r.X+127,cy-7)};
 Color c=i>=10?Gem(i):selected?mint:ink;
 using(var pen=new Pen(c,s*Stroke(i)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
 using(var brush=new SolidBrush(c)){Shaft(pen,pts);Tip(brush,pts[3],1,0);}
 style=saved;s=cell;
 }
 }}

 string GemName(int i){return T(new[]{"ruby","emerald","gold","diamond","legend"}[i-10]);}
 Color Gem(int id){
 return (light?new[]{Color.FromArgb(160,30,113),Color.SeaGreen,Color.DarkGoldenrod,Color.SteelBlue,Color.BlueViolet}:new[]{Color.HotPink,Color.MediumSpringGreen,Color.Gold,Color.DeepSkyBlue,Color.Violet})[id-10];}
 static readonly float[] Thickness={.178f,.135f,.17f,.14f,.19f,.145f,.20f,.13f,.15f,.16f,.15f,.15f,.16f,.14f,.18f};
 float Stroke(int i){return Thickness[i];}
 // Formas normalizadas em unidades de grade. A mesma geometria serve à prévia e ao jogo.
 void StyledTip(Brush brush,PointF h,float dx,float dy){
 using(var shape=new GraphicsPath())
 using(var m=new Matrix(s*dx,s*dy,-s*dy,s*dx,h.X,h.Y)){
 switch(style){
 case 10:case 11:case 12:case 13:case 14:
 shape.AddPolygon(new[]{new PointF(.39f,0),new PointF(-.05f,.31f),new PointF(-.31f,0),new PointF(-.05f,-.31f)});
 if(style==11||style==14)shape.AddRectangle(new RectangleF(-.41f,-.21f,.085f,.42f));
 if(style==12||style==14)shape.AddPolygon(new[]{new PointF(.17f,0),new PointF(-.05f,.13f),new PointF(-.05f,-.13f)});
 if(style==13)shape.AddEllipse(-.15f,-.12f,.24f,.24f);
 shape.Transform(m);
 using(var gem=new SolidBrush(((SolidBrush)brush).Color==ink?Gem(style):((SolidBrush)brush).Color))g.FillPath(gem,shape);
 return;
 case 1: case 3:
 using(var pen=new Pen(brush,Math.Max(1,s*.14f)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
 for(int k=0;k<(style==3?2:1);k++){
 float x=.26f-k*.31f;
 var v=new[]{new PointF(x-.31f,-.29f),new PointF(x,0),new PointF(x-.31f,.29f)};
 m.TransformPoints(v);g.DrawLines(pen,v);}
 var spine=new[]{new PointF(0,0),new PointF(.21f,0)};m.TransformPoints(spine);g.DrawLines(pen,spine);}
 return;
 case 2:shape.AddPolygon(new[]{new PointF(.38f,0),new PointF(-.32f,.33f),new PointF(-.12f,0),new PointF(-.32f,-.33f)});break;
 case 4:shape.AddPolygon(new[]{new PointF(.36f,0),new PointF(-.02f,.32f),new PointF(-.32f,.2f),new PointF(-.32f,-.2f),new PointF(-.02f,-.32f)});break;
 case 5:
 shape.AddBezier(-.22f,-.27f,.08f,-.27f,.12f,-.12f,.39f,0);
 shape.AddBezier(.39f,0,.12f,.12f,.08f,.27f,-.22f,.27f);
 shape.AddBezier(-.22f,.27f,-.36f,.14f,-.36f,-.14f,-.22f,-.27f);break;
 case 6:
 shape.AddPolygon(new[]{new PointF(.38f,0),new PointF(.03f,.35f),new PointF(-.17f,.35f),new PointF(-.17f,-.35f),new PointF(.03f,-.35f)});break;
 case 7:
 shape.AddPolygon(new[]{new PointF(.37f,0),new PointF(-.25f,.34f),new PointF(-.25f,-.34f)});
 shape.AddPolygon(new[]{new PointF(.15f,0),new PointF(-.13f,.15f),new PointF(-.13f,-.15f)});break;
 case 8:
 shape.AddPolygon(new[]{new PointF(.37f,0),new PointF(-.08f,.27f),new PointF(-.08f,-.27f)});
 shape.AddRectangle(new RectangleF(-.32f,-.27f,.12f,.54f));break;
 case 9:
 shape.AddPolygon(new[]{new PointF(.39f,0),new PointF(.01f,.12f),new PointF(-.29f,.34f),new PointF(-.19f,0),new PointF(-.29f,-.34f),new PointF(.01f,-.12f)});break;
 }
 shape.Transform(m);g.FillPath(brush,shape);
 }}
}
