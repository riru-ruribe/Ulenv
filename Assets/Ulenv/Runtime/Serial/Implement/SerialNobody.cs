using System;
using UnityEngine;

namespace Ulenv
{
#if EXIST_REFMATA
    [RefMata.RefMatable]
#endif
    public sealed partial class SerialNobody : SerialComponent<SerialNobody>, IAwakable, INotifiable, IDisposable
    {
        [SerializeReference, InterfaceField] INobodyResolvable resolvable = default;
        bool IAwakable.Lazy => true;
        bool INotifiable.Once => resolvable.Once;
        public override SerialNobody Value => this;
        public T Inner<T>() where T : class, INobodyResolvable => resolvable as T;
        void IAwakable.Awaken(IModuleMap moduleMap) => resolvable.Awaken(moduleMap);
        public void Notify(IModuleMap moduleMap) => resolvable.Notify(moduleMap);
        public void Dispose() => resolvable.OnDestroy();
    }
}
