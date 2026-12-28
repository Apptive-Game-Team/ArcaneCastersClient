using System;
using System.Collections;
using System.Collections.Generic;
using Data.Versioning;

namespace Data.Magic
{
    public class MagicInfoDataSource : VersionedDataSource<MagicInfoDataSource, MagicInfoApiClient, MagicInfoResponse>
    {
        public const string PlayerPrefsKeyName = "MagicInfoData";

        private const string RuntimeObjectName = nameof(MagicInfoDataSource);

        protected override string PlayerPrefsKey => PlayerPrefsKeyName;

        private List<MagicInfoDto> magics;

        public new static MagicInfoDataSource Instance => GetOrCreateInstance(RuntimeObjectName);

        public static IReadOnlyList<MagicInfoDto> GetCachedMagics() => Instance.magics;

        protected override void Awake()
        {
            base.Awake();
            // 구버전이 displayStats를 버리고 최신 버전만 저장했어도 캐시된 카드는 유지한다.
            if (magics != null && magics.Count > 0 && !magics.Exists(m => m?.displayStats is Newtonsoft.Json.Linq.JObject))
                Version = null;
        }

        protected override void InitializeData()
        {
            magics = new List<MagicInfoDto>();
        }

        protected override void ProcessResponse(MagicInfoResponse response)
        {
            // Server payloads replace the cached set so removed magics do not linger locally.
            magics = response.magics != null
                ? new List<MagicInfoDto>(response.magics)
                : new List<MagicInfoDto>();
        }

        protected override MagicInfoResponse BuildSaveResponse()
        {
            return new MagicInfoResponse
            {
                magics = magics ?? new List<MagicInfoDto>()
            };
        }

        public void GetMagics(Action<List<MagicInfoDto>> callback)
        {
            callback?.Invoke(magics);
        }

        public void RefreshMagics(Action<List<MagicInfoDto>> callback = null)
        {
            StartCoroutine(RefreshMagicsRoutine(callback));
        }

        private IEnumerator RefreshMagicsRoutine(Action<List<MagicInfoDto>> callback)
        {
            yield return UpdateData();
            callback?.Invoke(magics);
        }
    }
}
