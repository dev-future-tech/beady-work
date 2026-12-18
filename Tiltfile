# Beady Work on minikube. Run with: tilt up --port 10351
allow_k8s_contexts('minikube')
if k8s_context() != 'minikube':
    fail("kubectl's context is %s: switch to minikube first" % k8s_context())

local('deploy/scripts/local-secrets.sh', quiet=True)
k8s_yaml(kustomize('deploy/k8s/overlays/local'))

custom_build(
    'localhost/beadywork',
    'deploy/scripts/build-image.sh $EXPECTED_REF .',
    deps=['Dockerfile', 'global.json', 'Directory.Build.props', '.editorconfig', 'src'],
    ignore=['src/**/bin', 'src/**/obj'],
    skips_local_docker=True,
    disable_push=True,
)

k8s_resource('postgres', labels=['services'])
k8s_resource('seaweedfs', labels=['services'])
k8s_resource('keycloak', port_forwards=['8091:8080'], resource_deps=['postgres'], labels=['services'])
k8s_resource('keycloak-users', resource_deps=['keycloak'], labels=['services'])
k8s_resource('beady-migrate', resource_deps=['postgres'], labels=['app'])
k8s_resource(
    'beady-web',
    port_forwards=['8090:8080'],
    resource_deps=['beady-migrate', 'seaweedfs', 'keycloak'],
    links=['http://localhost:8090'],
    labels=['app'],
)
