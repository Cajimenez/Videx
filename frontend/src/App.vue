<template>
  <NavbarComponent />
  <main>
    <RouterView />
  </main>
  <FooterComponent />
</template>

<script setup>
import NavbarComponent from '@/components/layout/NavbarComponent.vue'
import FooterComponent from '@/components/layout/FooterComponent.vue'
</script>
