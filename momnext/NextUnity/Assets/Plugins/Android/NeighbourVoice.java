package game.momnext;
import android.app.Activity;
import android.speech.tts.TextToSpeech;
import android.speech.tts.Voice;
import java.util.Locale;

// Only use installed offline voices. The caller keeps subtitles enabled independently.
public final class NeighbourVoice {
    private TextToSpeech tts;
    private volatile boolean available;
    private volatile boolean closed;
    private final Activity activity;
    public NeighbourVoice(Activity owner) {
        activity=owner;
        owner.runOnUiThread(()->{
            if(closed)return;
            try { tts=new TextToSpeech(owner.getApplicationContext(), s->available=s==TextToSpeech.SUCCESS); }
            catch(RuntimeException ignored){available=false;}
        });
    }
    public void speak(String language, String text){
        if(!available||closed)return;
        activity.runOnUiThread(()->{
            if(closed||tts==null)return;
            try {
                for(Voice v:tts.getVoices()){
                    if(v.isNetworkConnectionRequired()||!v.getLocale().getLanguage().equals(language))continue;
                    if(v.getFeatures()!=null&&v.getFeatures().contains("notInstalled"))continue;
                    if(tts.setVoice(v)!=TextToSpeech.SUCCESS)continue;
                    tts.setPitch(1.12f);tts.setSpeechRate(1.06f);
                    tts.speak(text,TextToSpeech.QUEUE_FLUSH,null,"chase");return;
                }
            } catch(RuntimeException ignored){available=false;}
        });
    }
    public void stop(){
        activity.runOnUiThread(()->{if(tts!=null)tts.stop();});
    }
    public void release(){
        closed=true;
        activity.runOnUiThread(()->{if(tts!=null){tts.stop();tts.shutdown();tts=null;}});
    }
}
