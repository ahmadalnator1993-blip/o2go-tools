import json, sys, os
BASE = "https://ahmadalnator1993-blip.github.io/o2go-tools/halaqat/"
anbar_titles = [("الخروج","The Release"),("الشاهد الصامت","The Silent Witness"),("آدم","Adam"),("الصفقة","The Deal"),("الفخ","The Trap"),("ثمن الصمت","The Price of Silence"),("قلب العنبر","Heart of Amber"),("الابن","The Son"),("النار","The Fire"),("العطر الأخير","The Last Scent")]
def eps(sid, titles=None, n=10, dur=86):
    out=[]
    for i in range(1,n+1):
        t = titles[i-1] if titles else (f"الحلقة {i}", f"Episode {i}")
        out.append({"n":i,"title":t[0],"titleEn":t[1],"dur":dur,"video":f"{sid}/e{i}.mp4","thumb":f"{sid}/e{i}.jpg"})
    return out
cat = {
 "version": 1,
 "mediaBase": BASE + "media/",
 "economy": {"episodeCost":30,"welcomeCoins":50,"daily":[10,10,15,15,20,25,50],"adUnlocksPerDay":15,"coinAdsPerDay":5,"coinAdReward":10},
 "ads": {"interstitialEveryEpisodes":3,"interstitialGapSec":120,"appOpen":True},
 "products": {
  "coins":[{"id":"coins_100","coins":100,"bonus":0,"price":"$0.99"},{"id":"coins_300","coins":300,"bonus":30,"price":"$2.99","hot":True},{"id":"coins_600","coins":600,"bonus":120,"price":"$4.99"},{"id":"coins_1500","coins":1500,"bonus":500,"price":"$9.99"}],
  "vip":[{"id":"vip_weekly","period":"week","price":"$1.99"},{"id":"vip_monthly","period":"month","price":"$5.99","best":True}]},
 "series":[
  {"id":"anbar","title":"عنبر","titleEn":"Amber","tagline":"سبع سنوات في السجن… والآن جاء وقت الحساب","taglineEn":"Seven years in prison… now it's time to settle the score",
   "description":"بعد سبع سنوات في السجن بتهمة تسميم أبيه، يخرج سليم الرّاشد ليجد عمّه قد استولى على دار العطور. ومن قلب الدار يبدأ انتقامه، عطرًا بعد عطر.",
   "descriptionEn":"After seven years in prison for poisoning his father, Salim Al-Rashed walks out to find his uncle has taken the family perfume house. His revenge begins from inside it.",
   "genres":["انتقام","دراما"],"genresEn":["Revenge","Drama"],"colors":["#C77A1E","#2B6CB0","#140c06"],"glyph":"🕯️","badge":"جديد","badgeEn":"New",
   "status":"live","freeEpisodes":3,"episodes":eps("anbar",anbar_titles)},
  {"id":"sahr","title":"الصهر","titleEn":"The Son-in-Law","tagline":"مسلسل قصير جديد","taglineEn":"A new short series",
   "description":"تفاصيل القصة تُضاف قريبًا.","descriptionEn":"Story details coming soon.",
   "genres":["دراما"],"genresEn":["Drama"],"colors":["#9B1B3A","#3a0d1a","#12060a"],"glyph":"💍",
   "status":"live","freeEpisodes":3,"episodes":eps("sahr")},
  {"id":"aqd","title":"عقد سنة","titleEn":"One-Year Contract","tagline":"مسلسل قصير جديد","taglineEn":"A new short series",
   "description":"تفاصيل القصة تُضاف قريبًا.","descriptionEn":"Story details coming soon.",
   "genres":["رومانسي","دراما"],"genresEn":["Romance","Drama"],"colors":["#B0456E","#2a3570","#0d0f1f"],"glyph":"📜",
   "status":"live","freeEpisodes":3,"episodes":eps("aqd")}
 ]}
out = sys.argv[1]
json.dump(cat, open(out,"w"), ensure_ascii=False, indent=1)
print("ok", out)
