angular.module('courseApp', ['ngRoute'])
    .config(['$routeProvider', '$httpProvider', function ($routeProvider, $httpProvider) {
        $routeProvider
            .when('/home', { templateUrl: 'views/home.html' })
            .when('/about', { templateUrl: 'views/about.html' })
            .when('/contact', { templateUrl: 'views/contact.html' })
            .when('/login', { templateUrl: 'views/login.html', controller: 'LoginController', controllerAs: 'vm' })
            .when('/register', { templateUrl: 'views/register.html', controller: 'RegisterController', controllerAs: 'vm' })
            .when('/dashboard', { templateUrl: 'views/dashboard.html', controller: 'DashboardController', controllerAs: 'vm', requiresLogin: true })
            .when('/notices', { templateUrl: 'views/notices.html', controller: 'NoticeController', controllerAs: 'vm', requiresLogin: true })
            .when('/classes', { templateUrl: 'views/classes.html', controller: 'ClassController', controllerAs: 'vm', requiresLogin: true, roles: ['Admin'] })
            .when('/courses/:id', { templateUrl: 'views/manage-course.html', controller: 'ManageCourseController', controllerAs: 'vm', requiresLogin: true, roles: ['Admin', 'Teacher'] })
            .when('/report', { templateUrl: 'views/report.html', controller: 'ReportController', controllerAs: 'vm', requiresLogin: true, roles: ['Student'] })
            .when('/courses', { templateUrl: 'views/courses.html', controller: 'CourseController', controllerAs: 'vm', requiresLogin: true })
            .when('/users', { templateUrl: 'views/users.html', controller: 'UserController', controllerAs: 'vm', requiresLogin: true, roles: ['Admin'] })
            .otherwise({ redirectTo: '/home' });

        $httpProvider.interceptors.push('authInterceptor');
    }])
    .run(['$rootScope', '$location', 'authService', function ($rootScope, $location, authService) {
        $rootScope.$on('$routeChangeStart', function (event, next) {
            if (next && next.requiresLogin && !authService.isLoggedIn()) {
                event.preventDefault();
                $location.path('/login');
            } else if (next && next.roles && next.roles.indexOf(authService.getRole()) === -1) {
                event.preventDefault();
                $location.path('/dashboard');
            }
        });
    }]);
