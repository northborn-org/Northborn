using Zenject;

namespace TheNorth.Installers
{
    public class LevelDataInstaller : MonoInstaller
    {
        public LevelData levelData;
        //public LevelData[] levelDatas;

        public override void InstallBindings()
        {
            Container.BindInstance(levelData)
                     //.WithId(LevelData.IdName)
                     .AsCached()
                     .NonLazy();

            //foreach (var level in levelDatas)
            //{
            //    Container.BindInstance(level)
            //             .WithId(level.IdName)
            //             .AsCached()
            //             .NonLazy();
            //}
        }
    }
}