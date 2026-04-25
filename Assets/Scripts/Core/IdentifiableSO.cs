using UnityEngine;

namespace DetectiveGame.Core
{
    public class IdentifiableSO : ScriptableObject
    {
        [SerializeField] private string _id;
        public string Id => _id;

        [ContextMenu("Generate ID")]
        private void GenerateID()
        {
            _id = System.Guid.NewGuid().ToString();
        }

        public override bool Equals(object obj)
        {
            return obj is IdentifiableSO other && _id == other._id;
        }

        public override int GetHashCode()
        {
            return _id.GetHashCode();
        }

        public static bool operator ==(IdentifiableSO a, IdentifiableSO b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;
            return a._id == b._id;
        }

        public static bool operator !=(IdentifiableSO a, IdentifiableSO b)
        {
            return !(a == b);
        }
    }
}
