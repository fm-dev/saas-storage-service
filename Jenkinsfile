pipeline {
    agent any

    options {
        disableConcurrentBuilds()
        timeout(time: 20, unit: 'MINUTES')
        buildDiscarder(logRotator(numToKeepStr: '10', artifactNumToKeepStr: '5'))
    }

    environment {
        DOTNET_ROOT = "${env.JENKINS_HOME}/tools/dotnet10"
        PATH = "${env.JENKINS_HOME}/tools/dotnet10:${env.PATH}"
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        DOTNET_NOLOGO = '1'
    }

    stages {
        stage('Prepare .NET SDK') {
            steps {
                dir('artifacts') {
                    deleteDir()
                }
                sh '''
                    set -eu
                    if [ ! -x "$DOTNET_ROOT/dotnet" ]; then
                        curl --fail --silent --show-error --location https://dot.net/v1/dotnet-install.sh --output "$WORKSPACE/dotnet-install.sh"
                        bash "$WORKSPACE/dotnet-install.sh" --channel 10.0 --install-dir "$DOTNET_ROOT" --no-path
                    fi
                    dotnet --info
                '''
            }
        }

        stage('Restore') {
            steps {
                sh 'dotnet restore saas-storage-service.slnx --configfile NuGet.Config'
            }
        }

        stage('Build') {
            steps {
                sh 'dotnet build saas-storage-service.slnx --configuration Release --no-restore'
            }
        }

        stage('Unit tests') {
            steps {
                sh 'dotnet test SaasStorage.UnitTest/SaasStorage.UnitTest.csproj --configuration Release --no-build --no-restore --logger "trx;LogFileName=tests.trx" --results-directory artifacts/tests'
            }
        }

        stage('Publish artifact') {
            steps {
                sh '''
                    set -eu
                    dotnet publish API/SaasStorage.API.csproj --configuration Release --no-build --no-restore --output artifacts/api
                    cd artifacts/api
                    zip --quiet --recurse-paths ../saas-storage-service-api.zip .
                '''
            }
        }
    }

    post {
        always {
            archiveArtifacts artifacts: 'artifacts/*.zip,artifacts/tests/*.trx', allowEmptyArchive: true
        }
    }
}
