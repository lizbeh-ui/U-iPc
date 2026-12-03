using System;
using UnityEngine;
namespace PcFixLab
{
    public interface ICareerRepository
    {CareerProfile Load(out SimulationSession session);void Save(CareerProfile profile,SimulationSession session);}
    public sealed class PlayerPrefsCareerRepository : ICareerRepository
    {
        const string Key="UIPC_CAREER_V2";
        public CareerProfile Load(out SimulationSession session)
        {
            session=null;string json=PlayerPrefs.GetString(Key,"");
            if(json!="")
            {
                try{var d=JsonUtility.FromJson<CareerSnapshot>(json);var p=CareerProfile.Restore(d);if(d.active!=null)session=SimulationSession.Restore(p,d.active);return p;}
                catch(Exception e){PlayerPrefs.SetString(Key+"_backup",json);session=null;Debug.LogWarning("U-iPC: copia del guardado inválido conservada. "+e.Message);return new CareerProfile();}
            }
            var profile=new CareerProfile();
            int n=Mathf.Clamp(PlayerPrefs.GetInt("CompletedOrders",0),0,3);
            if(n>0){var d=profile.Export();d.balance+=Mathf.Max(0,PlayerPrefs.GetInt("Credits",0));d.records=new LevelRecord[n];for(int i=0;i<n;i++)d.records[i]=new LevelRecord{level=i,score=85,stars=3};profile=CareerProfile.Restore(d);}
            return profile;
        }
        public void Save(CareerProfile profile,SimulationSession session)
        {if(profile==null)return;PlayerPrefs.SetString(Key,JsonUtility.ToJson(profile.Export(session?.Export())));PlayerPrefs.Save();}
    }
}
