import org.jetbrains.kotlin.gradle.dsl.JvmTarget

// Pure Kotlin game rules, shared by the app. No Android code here so the
// rules can be unit tested on the JVM: ./gradlew :engine:test
plugins {
    alias(libs.plugins.kotlin.jvm)
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

kotlin {
    compilerOptions { jvmTarget.set(JvmTarget.JVM_17) }
}

dependencies {
    testImplementation(libs.junit)
}
