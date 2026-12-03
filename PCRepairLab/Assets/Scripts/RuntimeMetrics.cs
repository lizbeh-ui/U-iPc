using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
namespace PcFixLab
{
    public sealed class RuntimeMetrics : MonoBehaviour
    {
        float time,sum,min=1000,max;int frames;long peak;
        public void Sample()
        {time+=Time.unscaledDeltaTime;if(time<3||Time.unscaledDeltaTime<=0)return;float dt=Time.unscaledDeltaTime;sum+=dt;frames++;min=Mathf.Min(min,dt);max=Mathf.Max(max,dt);peak=Math.Max(peak,Profiler.GetTotalAllocatedMemoryLong());}
        public void Write(string directory)
        {
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            string value(float n)=>n.ToString("0.00",culture);
            File.WriteAllText(Path.Combine(directory,"rendimiento.txt"),"U-iPC Master: recorrido automático, después de 3 s de calentamiento\n"+
                "Frames="+frames+"\nDurationSeconds="+value(sum)+"\nAverageFPS="+value(frames/Mathf.Max(.001f,sum))+"\nWorstFrameMs="+value(max*1000)+"\nUnityAllocatedPeakMiB="+value(peak/1048576f)+
                "\nResolution="+UnityEngine.Screen.width+"x"+UnityEngine.Screen.height+"\nGPU="+SystemInfo.graphicsDeviceName+"\nUnity="+Application.unityVersion+"\nScope=Short automated campaign; not a hardware minimum or long-session benchmark.\n");
        }
    }
}
