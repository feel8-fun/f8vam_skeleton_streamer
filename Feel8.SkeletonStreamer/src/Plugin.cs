using System;
using System.Linq;
using MVR.FileManagementSecure;
using UnityEngine;
using System.Collections.Generic;
using SkeletonStreamer.Skeleton;
using SkeletonStreamer.Networking;

namespace SkeletonStreamer
{
    public partial class Plugin : MVRScript
    {
        public static readonly string PluginName = "SkeletonStreamer";
        public static readonly string PluginAuthor = "Feel8";

        private const string DefaultRemoteHost = "127.0.0.1";
        private const int DefaultRemotePort = 39540;

        private readonly List<ISkeletonParser> _skeletonParsers = new List<ISkeletonParser>();
        private UdpSkeletonSender _udpSender;
        private bool _initialized;
        private bool _isLoading;

        private void InitializeUdpSender()
        {
            DisposeUdpSender();
            try
            {
                _udpSender = new UdpSkeletonSender(DefaultRemoteHost, DefaultRemotePort, SuperController.LogError);
                SuperController.LogMessage($"UDP sender -> {DefaultRemoteHost}:{DefaultRemotePort}");
            }
            catch (Exception ex)
            {
                SuperController.LogError($"Failed to initialize UDP sender: {ex.Message}");
            }
        }

        private void DisposeUdpSender()
        {
            if (_udpSender == null)
                return;

            _udpSender.Dispose();
            _udpSender = null;
        }

        private void RefreshSkeletonParsers()
        {
            _skeletonParsers.Clear();

            foreach (var atom in SuperController.singleton.GetAtoms())
            {
                ISkeletonParser parser;
                if (SkeletonParserFactory.TryCreate(atom, out parser))
                {
                    SuperController.LogMessage($"Added skeleton parser for atom: {atom.name} (type: {atom.type})");
                    _skeletonParsers.Add(parser);
                }
            }
        }


        public override void Init()
        {
            base.Init();

            SuperController.LogMessage("Init");
            InitializeUdpSender();
            RefreshSkeletonParsers();
        }

        public override void InitUI()
        {
            base.InitUI();
            SuperController.LogMessage("InitUI");

            _initialized = true;
        }

        protected void Update()
        {
            //if (SuperController.singleton.isLoading)
            //    //ComponentCache.Clear();

            if (!_initialized || SuperController.singleton.isLoading)
                return;
        }

        protected void FixedUpdate()
        {
            if (!_initialized)
                return;

            var isLoading = SuperController.singleton.isLoading;
            if (!_isLoading && isLoading)
                OnSceneChanging();
            else if (_isLoading && !isLoading)
                OnSceneChanged();
            _isLoading = isLoading;



            foreach (var parser in _skeletonParsers)
            {
                // SkeletonData can be consumed by the motion source / output targets.
                var skeletonData = parser.GetSkeletonData();
                
                _udpSender?.Send(skeletonData);

                //foreach (var bone in skeletonData.bones)
                //{
                //    //SuperController.LogMessage($"-{bone.name}:{bone.x}, {bone.y}, {bone.z}|{bone.qx}, {bone.qy}, {bone.qz}, {bone.qw}");
                //}
            }
        }

        protected void OnSceneChanging()
        {

            SuperController.LogMessage("On Scene Changing");
        }


        protected void OnSceneChanged()
        {
            SuperController.LogMessage("On Scene Changed");

            RefreshSkeletonParsers();
        }

        protected void OnDestroy()
        {
            //try
            //{
            //    _device?.Dispose();
            //}
            //catch (Exception e)
            //{
            //    SuperController.LogError("Exception caught: " + e);
            //}
            DisposeUdpSender();
            SuperController.LogMessage("On Destroy");
        }
    }
}
