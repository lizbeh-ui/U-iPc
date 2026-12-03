using System;
using System.Collections.Generic;
using UnityEngine;
namespace PcFixLab
{
    public sealed class MountZone : MonoBehaviour
    {
        public PartKind Kind {get;private set;}
        public int EnterCount {get;private set;}
        readonly HashSet<RepairablePart> contacts=new HashSet<RepairablePart>();
        public event Action<RepairablePart> PartEntered;
        public void Configure(PartKind kind){Kind=kind;contacts.Clear();}
        void OnTriggerEnter(Collider other)
        {var part=other.GetComponentInParent<RepairablePart>();if(part==null)return;contacts.Add(part);EnterCount++;PartEntered?.Invoke(part);}
        void OnTriggerStay(Collider other){var p=other.GetComponentInParent<RepairablePart>();if(p!=null)contacts.Add(p);}
        void OnTriggerExit(Collider other){var p=other.GetComponentInParent<RepairablePart>();if(p!=null)contacts.Remove(p);}
        public bool Accepts(RepairablePart part)=>part!=null&&part.Kind==Kind&&contacts.Contains(part);
    }
}
