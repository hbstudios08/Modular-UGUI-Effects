using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    [Serializable]
    public sealed class StaticAppElement
    {
        public string Id;
        public GameObject Target;
    }
    [Serializable]
    public sealed class StaticAppScreen
    {
        public string ScreenId;
        public RectTransform Root;
        public List<StaticAppElement> Elements=new List<StaticAppElement>();
    }
}
