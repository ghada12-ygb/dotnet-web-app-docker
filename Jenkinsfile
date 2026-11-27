node {
    def image = "ghada1a/dotnet-web-app:${env.BUILD_NUMBER}"

    stage('Checkout') {
        checkout scm
    }
    stage('Build image') {
        sh "docker build -t ${image} ."
    }
    stage('Push image') {
        withCredentials([usernamePassword(credentialsId: 'dockerhub', usernameVariable: 'HUB_USER', passwordVariable: 'HUB_TOKEN')]) {
            sh 'echo "$HUB_TOKEN" | docker login -u "$HUB_USER" --password-stdin'
        }
        sh "docker push ${image}"
    }
    stage('Deploy Swarm') {
        withEnv(["IMAGE=${image}", "DOCKER_HOST=ssh://ghada@192.168.146.131"]) {
            withCredentials([string(credentialsId: 'db-password', variable: 'DB_PASSWORD')]) {
                sshagent(['serveur-ssh']) {
                    sh 'docker stack deploy -c docker-stack.yml webapp'
                    sh 'docker service ls'
                }
            }
        }
    }
}
