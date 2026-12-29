using Cysharp.Threading.Tasks;
using NaughtyAttributes;
using RamenSea.Foundation3D.Components.Recyclers;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Tests.Recyclers
{
    public class TestRecycler : MonoBehaviour
    {

        [SerializeField] private AddressableRecyclerBehavior recycler;
        [SerializeField] private AssetReference testAsset;
        [SerializeField] private AssetReference testAssetAgain;
        [SerializeField] private AssetReference testAsset2;
        [SerializeField] private AssetReference testAsset3;
        [Button("Test spawn")]
        public void TestSpawn()
        {
            this.recycler.Get<AddressableTestObj1>(this.testAsset, this.destroyCancellationToken).Forget();
        }
        [Button("Test spawn Again")]
        public void TestSpawnAgain()
        {
            this.recycler.Get<AddressableTestObj1>(this.testAssetAgain, this.destroyCancellationToken).Forget();
        }
        [Button("Test spawn 2")]
        public void TestSpawn2()
        {
            this.recycler.Get<AddressableTestObj2>(this.testAsset2, this.destroyCancellationToken).Forget();
        }
        [Button("Test spawn 3")]
        public void TestSpawn3()
        {
            this.recycler.Get<AddressableTestObj1>(this.testAsset3, this.destroyCancellationToken).Forget();
        }
    }
}
