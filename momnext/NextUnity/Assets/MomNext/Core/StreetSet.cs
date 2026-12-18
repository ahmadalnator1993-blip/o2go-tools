namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        int streetIndex;
        // One busy side of a fork at a time. Keep the path suggested by the map,
        // all mandatory rows, and the mother's scheduled throws intact.
        void DressFork(Hazard h){
            if(PlayingMom||h.Type==HazType.Throw||Mode!=Sprint.Free)return;
            int district=Plan.Stage?.Id??(1+_rowCur/5%30);
            int form=(streetIndex++ + district)%4;
            if(Plan.Stage==null){
                // Free runs include authored puzzle rows. Preserve the solver's move.
                if(h.Type==HazType.Cat||h.Type==HazType.Melon||h.Type==HazType.RoofGap||_rowCur%4==0)return;
                form=Moves.Jump(h.Type)?0:Moves.Slide(h.Type)?1:2+streetIndex%2;
            }
            h.Skin=100+4*(district-1)+form;
            if(Plan.Stage!=null)h.Type=form==0?HazType.Box:form==1?HazType.Rug:form==2?HazType.Wall:HazType.Stall;
        }
        public static float Hurdle(int skin)=>.48f+(skin-100)/4%5*.08f;
        public static float Clearance(int skin)=>.82f+(skin-100)/4%4*.08f;
    }
}
