import React, { useEffect, useRef, useState } from 'react';
import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls';
import { FBXLoader } from 'three/examples/jsm/loaders/FBXLoader';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader';

function release(model) {
    const geometries = new Set();
    const materials = new Set();
    const textures = new Set();
    model.traverse(object => {
        if (object.geometry) geometries.add(object.geometry);
        for (const material of [object.material].flat().filter(Boolean)) materials.add(material);
    });
    for (const material of materials) {
        for (const value of Object.values(material)) {
            if (value?.isTexture) textures.add(value);
        }
        material.dispose();
    }
    for (const geometry of geometries) geometry.dispose();
    for (const texture of textures) texture.dispose();
}

export default function ModelViewer({ url }) {
    const hostRef = useRef(null);
    const [status, setStatus] = useState('Загружаем модель…');

    useEffect(() => {
        const host = hostRef.current;
        let renderer;
        try {
            renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
        } catch {
            setStatus('Просмотр в 3D недоступен на этом устройстве.');
            return undefined;
        }
        renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
        renderer.domElement.style.touchAction = 'none';
        host.appendChild(renderer.domElement);
        const camera = new THREE.PerspectiveCamera(42, 1, 0.01, 1000);
        const scene = new THREE.Scene();
        scene.add(new THREE.HemisphereLight(0xffffff, 0x7d7494, 2));
        const light = new THREE.DirectionalLight(0xffffff, 2);
        light.position.set(3, 5, 6);
        scene.add(light);
        const controls = new OrbitControls(camera, renderer.domElement);
        controls.enablePan = false;

        const render = () => renderer.render(scene, camera);
        controls.addEventListener('change', render);
        const resize = new ResizeObserver(() => {
            const { clientWidth, clientHeight } = host;
            if (!clientWidth || !clientHeight) return;
            renderer.setSize(clientWidth, clientHeight);
            camera.aspect = clientWidth / clientHeight;
            camera.updateProjectionMatrix();
            render();
        });
        resize.observe(host);

        let released = false;
        let model;
        const loader = url.endsWith('.glb') ? new GLTFLoader() : new FBXLoader();
        loader.loadAsync(url).then(asset => {
            const root = asset.scene || asset;
            if (released) {
                release(root);
                return;
            }
            model = root;
            const size = new THREE.Box3().setFromObject(root).getSize(new THREE.Vector3()).length();
            if (size > 0) root.scale.multiplyScalar(2 / size);
            const center = new THREE.Box3().setFromObject(root).getCenter(new THREE.Vector3());
            camera.position.copy(center).add(new THREE.Vector3(0, 0.35, 3));
            controls.target.copy(center);
            controls.update();
            scene.add(root);
            render();
            setStatus('');
        }).catch(() => {
            if (!released) setStatus('Не удалось загрузить модель. Можно продолжить оформление заказа.');
        });

        return () => {
            released = true;
            resize.disconnect();
            controls.dispose();
            if (model) release(model);
            renderer.dispose();
            renderer.domElement.remove();
        };
    }, [url]);

    return <div>
        {status && <p role="status">{status}</p>}
        <div className="model-viewer" ref={hostRef} aria-label="Интерактивная 3D-модель" />
    </div>;
}
