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
            recycler.Get<AddressableTestObj1>(testAsset, destroyCancellationToken).Forget();
        }
        [Button("Test spawn Again")]
        public void TestSpawnAgain()
        {
            recycler.Get<AddressableTestObj1>(testAssetAgain, destroyCancellationToken).Forget();
        }
        [Button("Test spawn 2")]
        public void TestSpawn2()
        {
            recycler.Get<AddressableTestObj2>(testAsset2, destroyCancellationToken).Forget();
        }
        [Button("Test spawn 3")]
        public void TestSpawn3()
        {
            recycler.Get<AddressableTestObj1>(testAsset3, destroyCancellationToken).Forget();
        }
    }
}
