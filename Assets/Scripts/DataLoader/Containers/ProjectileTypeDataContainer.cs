using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ProjectileTypeDataContainer : ProjectileTypeDataDictionaryContainer
    {
        private Dictionary<ProjectileType, ProjectileTypeData> _projectileTypeDict = new Dictionary<ProjectileType, ProjectileTypeData>();

        public ProjectileTypeData Get(ProjectileType projectileType)
        {
            return _projectileTypeDict.TryGetValue(projectileType, out var data) ? data : null;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _projectileTypeDict = new Dictionary<ProjectileType, ProjectileTypeData>(count);
        }

        protected override void SubCollectionAdd(int key, ProjectileTypeData data)
        {
            base.SubCollectionAdd(key, data);
            _projectileTypeDict[data.ProjectileType] = data;
        }
    }
}
