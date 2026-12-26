using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LLib.UI
{
    public class ScrollRectSnapEffect : ScrollRectEffect, IEndDragHandler, IBeginDragHandler
    {
        [SerializeField] private AnimationCurve _snapCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [SerializeField] private float _snapDuration = 0.2f;
        [SerializeField] private bool _useFlick = true;
        [SerializeField] private float _flickMaxDuration = 0.3f;
        [SerializeField] private float _flickMinDistance = 5f;
        
        private int _cachedChildCount;
        private Coroutine _snapCoroutine;
        private RectTransform _dragStartTarget;
        private float _dragStartTime;
        
        
        public int Index { get; private set; } = -1;
        public RectTransform Target { get; private set; }
        
        public AnimationCurve SnapCurve
        {
            get
            {
                return _snapCurve;
            }
            set
            {
                _snapCurve = value;
            }
        }
        
        private RectTransform ViewPort => _scrollRect.viewport;
        private RectTransform Content =>  _scrollRect.content;
        
        public event Action<int, RectTransform> OnSnapped;

        

        protected override void Awake()
        {
            base.Awake();
            
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            IEnumerator DelaySnapCoroutine()
            {
                yield return new WaitForEndOfFrame();
                Snap();
            }
            
            StartCoroutine(DelaySnapCoroutine());
        }
        
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_snapCoroutine != null)
            {
                StopCoroutine(_snapCoroutine);

                _snapCoroutine = null;
            }

            _effectCore.UpdateItems();

            _dragStartTarget = FindCenterItem().RectTransform;
            _dragStartTime = Time.unscaledTime;
        }

        
        public void OnEndDrag(PointerEventData eventData)
        {
            if (_useFlick && TryGetFlickTarget(eventData, out var target))
            {
                StartSnapCoroutine(target);

                return;
            }

            Snap();
        }


        public override void OnRefreshed(IReadOnlyList<ScrollItem> items)
        {
            Snap();
        }

        public override void OnUpdated(IReadOnlyList<ScrollItem> items)
        {
        }
        
        
        public void Snap(bool useAnimation = true)
        {
            if (Content == null || 
                Content.childCount == 0 ||
                ViewPort == null)
                return;
            
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);

            _effectCore.UpdateItems();

            var centerItem = FindCenterItem();

            if (centerItem.RectTransform != null)
            {
                StartSnapCoroutine(centerItem.RectTransform, useAnimation);
            }
        }

        public void Snap(RectTransform target, bool useAnimation = true)
        {
            if (target == null)
                return;
            
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);
            
            _effectCore.UpdateItems();

            var item = _effectCore.Items.FirstOrDefault(item => item.RectTransform == target);
            if (item.RectTransform == null)
                return;
            
            StartSnapCoroutine(target, useAnimation);
        }

        private ScrollItem FindCenterItem()
        {
            ScrollItem centerItem = new();
            centerItem.Distance = float.MaxValue;

            foreach (var item in _effectCore.Items)
            {
                if (item.IsActive && item.Distance < centerItem.Distance)
                {
                    centerItem = item;
                }
            }

            return centerItem;
        }

        private bool TryGetFlickTarget(PointerEventData eventData, out RectTransform target)
        {
            target = null;

            if (_dragStartTarget == null)
                return false;

            if (Time.unscaledTime - _dragStartTime > _flickMaxDuration)
                return false;

            Vector2 delta = eventData.position - eventData.pressPosition;
            float axisDelta = _scrollRect.horizontal ? delta.x : delta.y;

            if (Mathf.Abs(axisDelta) < _flickMinDistance)
                return false;

            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);

            _effectCore.UpdateItems();

            var items = _effectCore.Items.ToList();
            int startIndex = items.FindIndex(item => item.RectTransform == _dragStartTarget);

            if (startIndex < 0)
                return false;

            // 가로: 왼쪽으로 드래그 -> 다음 / 세로: 위로 드래그 -> 다음
            bool toNext = _scrollRect.horizontal ? axisDelta < 0 : axisDelta > 0;
            int step = toNext ? 1 : -1;

            target = _dragStartTarget;

            for (int i = startIndex + step; i >= 0 && i < items.Count; i += step)
            {
                if (items[i].IsActive)
                {
                    target = items[i].RectTransform;

                    break;
                }
            }

            return true;
        }
        
        private void StartSnapCoroutine(RectTransform target, bool useAnimation = true)
        {
            if (_snapCoroutine != null)
            {
                StopCoroutine(_snapCoroutine);
            }

            Target = target;
            
            int index = -1;
            int i = 0;

            foreach (var item in _effectCore.Items)
            {
                if (item.RectTransform == target)
                {
                    index = i;

                    break;
                }

                i++;
            }

            Index = index;
            
            OnSnapped?.Invoke(Index, Target);
            
            _snapCoroutine = StartCoroutine(SnapCoroutine(target, useAnimation));
        }
        
        private IEnumerator SnapCoroutine(RectTransform target, bool useAnimation = true)
        {
            yield return new WaitForEndOfFrame();
            
            _scrollRect.velocity = Vector2.zero;
            
            Vector2 targetLocalPos = ViewPort.InverseTransformPoint(target.position);
            var snapPos = Content.localPosition - (Vector3)(targetLocalPos - ViewPort.rect.center);


            if (useAnimation && 
                _snapCurve != null && 
                _snapDuration > 0)
            {
                var startPos = Content.localPosition;
                
                float timer = _snapDuration;
                while (timer > 0)
                {
                    timer -= Time.deltaTime;

                    var t = 1 - (timer / _snapDuration);
                    
                    Content.localPosition = Vector2.LerpUnclamped(startPos, snapPos, _snapCurve.Evaluate(t));
                    
                    yield return null;
                }
            }
            
            Content.localPosition = snapPos;
            
            _scrollRect.velocity = Vector2.zero;

            _snapCoroutine = null;
        }
    }
}