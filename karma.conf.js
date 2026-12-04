module.exports = function (config) {
    config.set({
        basePath: '',
        frameworks: ['jasmine'],
        files: [
            'node_modules/angular/angular.js',
            'node_modules/angular-route/angular-route.js',
            'node_modules/angular-mocks/angular-mocks.js',
            'CourseApp.Api/wwwroot/app/app.js',
            'CourseApp.Api/wwwroot/app/services.js',
            'CourseApp.Api/wwwroot/app/controllers.js',
            'CourseApp.Api/wwwroot/app/portal.js',
            { pattern: 'CourseApp.Api/wwwroot/views/*.html', included: false },
            'ClientTests/*.spec.js'
        ],
        proxies: { '/views/': '/base/CourseApp.Api/wwwroot/views/' },
        reporters: ['progress'],
        browsers: ['ChromeHeadless'],
        singleRun: true
    });
};
